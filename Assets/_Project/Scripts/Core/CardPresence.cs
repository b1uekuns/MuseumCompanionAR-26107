using System;

namespace MuseumCompanion.Core
{
    /// <summary>
    /// Trạng thái hiện/ẩn của một thẻ, tách khỏi Vuforia để kiểm thử được trong Editor.
    /// ExhibitTarget báo trạng thái nhận diện vào đây; lớp này quyết định khi nào hiện mô hình và phát ExhibitEvents.
    /// Khi đang tạm dừng quét (<see cref="ExhibitEvents.Paused"/>), thẻ không hiện mô hình và không phát sự kiện;
    /// hết tạm dừng mà thẻ vẫn trong khung hình thì hiện lại.
    /// </summary>
    public sealed class CardPresence : IDisposable
    {
        readonly ArtifactData artifact;
        readonly Action<bool> setVisible;

        /// <summary>Đang hiện mô hình.</summary>
        public bool Shown { get; private set; }
        /// <summary>Camera đang thấy thẻ thật, không tính extended tracking.</summary>
        public bool InView { get; private set; }

        bool Blocked => ExhibitEvents.Paused && ExhibitEvents.PauseKeep != artifact;

        public CardPresence(ArtifactData artifact, Action<bool> setVisible)
        {
            this.artifact = artifact;
            this.setVisible = setVisible;
            ExhibitEvents.PauseChanged += OnPauseChanged;
        }

        public void Dispose() => ExhibitEvents.PauseChanged -= OnPauseChanged;

        /// <summary>Vuforia còn giữ được vị trí thẻ. inView = false khi chỉ còn extended tracking.</summary>
        public void Track(bool inView)
        {
            bool was = InView;
            InView = inView;
            if (Blocked) return;
            if (!Shown) { if (inView) Show(); return; }
            if (inView && !was)
            {
                // quay lại một thẻ cũ vẫn còn mô hình: chuyển bảng thông tin về thẻ này
                if (ExhibitEvents.Current != artifact) ExhibitEvents.RaiseFound(artifact);
                else ExhibitEvents.RaiseSeen(artifact);
            }
            else if (!inView && was) ExhibitEvents.RaiseUnseen(artifact);
        }

        /// <summary>Vuforia mất thẻ (mô hình được giữ thêm một chút, xem ExhibitTarget.lostDelay).</summary>
        public void OutOfView() => InView = false;

        public void Hide()
        {
            if (!Shown) return;
            Shown = false;
            setVisible(false);
            ExhibitEvents.RaiseLost(artifact);
        }

        void Show()
        {
            Shown = true;
            setVisible(true);
            ExhibitEvents.RaiseFound(artifact); // có thể mở bảng và tạm dừng ngay trong lời gọi này
        }

        void OnPauseChanged()
        {
            if (Blocked) Hide();
            else if (!Shown && InView) Show();
        }
    }
}
