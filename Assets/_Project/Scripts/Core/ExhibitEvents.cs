using System;

namespace MuseumCompanion.Core
{
    /// <summary>
    /// Sự kiện "thấy / mất hiện vật", tách khỏi Vuforia để giao diện và trò chơi
    /// không phụ thuộc trực tiếp vào SDK AR (và test được trong Editor không cần camera).
    /// ExhibitTarget (Vuforia) gọi RaiseFound / RaiseLost.
    /// </summary>
    public static class ExhibitEvents
    {
        public static event Action<ArtifactData> Found;
        public static event Action<ArtifactData> Lost;
        /// <summary>
        /// Thẻ đang nằm trong khung hình / vừa ra khỏi khung hình. Khác Found/Lost: Vuforia có thể giữ mô hình thêm một lúc
        /// sau khi thẻ ra khỏi khung hình (extended tracking), còn trò chơi truy tìm chỉ tính thẻ camera đang thấy thật.
        /// </summary>
        public static event Action<ArtifactData> Seen;
        public static event Action<ArtifactData> Unseen;
        /// <summary>Người dùng chạm vào một điểm chạm trên mô hình (tuần 3).</summary>
        public static event Action<ArtifactData, Hotspot> HotspotSelected;

        /// <summary>Hiện vật đang hiển thị gần nhất (null nếu chưa có).</summary>
        public static ArtifactData Current { get; private set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Found = null; Lost = null; Seen = null; Unseen = null; HotspotSelected = null; Current = null; PauseChanged = null; Paused = false; PauseKeep = null; }

        // ---------------- tạm dừng quét ----------------
        /// <summary>Đang mở bảng của trò chơi: thẻ nào cũng không hiện mô hình, không tính quét, trừ <see cref="PauseKeep"/>.</summary>
        public static bool Paused { get; private set; }
        /// <summary>Hiện vật vẫn được giữ mô hình khi tạm dừng (hiện vật vừa tìm thấy); null nếu ẩn hết.</summary>
        public static ArtifactData PauseKeep { get; private set; }
        public static event Action PauseChanged;

        public static void SetPaused(bool paused, ArtifactData keep = null)
        {
            if (!paused) keep = null;
            if (Paused == paused && PauseKeep == keep) return;
            Paused = paused;
            PauseKeep = keep;
            PauseChanged?.Invoke();
        }

        /// <summary>Bỏ tạm dừng mà không báo cho ai, dùng khi rời scene quét thẻ.</summary>
        public static void ClearPause() { Paused = false; PauseKeep = null; }

        public static void RaiseFound(ArtifactData a)
        {
            if (a == null) return;
            Current = a;
            EvalLog.Write("found", a.id);
            Found?.Invoke(a);
            RaiseSeen(a);
        }

        public static void RaiseSeen(ArtifactData a) { if (a != null) Seen?.Invoke(a); }
        public static void RaiseUnseen(ArtifactData a) { if (a != null) Unseen?.Invoke(a); }

        public static void RaiseHotspot(ArtifactData a, Hotspot h)
        {
            if (a == null || h == null) return;
            EvalLog.Write("hotspot", a.id, h.id);
            HotspotSelected?.Invoke(a, h);
        }

        public static void RaiseLost(ArtifactData a)
        {
            if (a == null) return;
            EvalLog.Write("lost", a.id);
            Lost?.Invoke(a);
            RaiseUnseen(a);
        }
    }
}
