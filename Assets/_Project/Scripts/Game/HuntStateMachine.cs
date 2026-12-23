using System;
using System.Collections.Generic;
using System.Linq;
using MuseumCompanion.Core;

namespace MuseumCompanion.Game
{
    public enum HuntState { Idle, ShowClue, WaitForScan, WrongTarget, Reward, Completed }

    /// <summary>
    /// Logic trò chơi truy tìm "Hành trình nhà khảo cổ" theo thiết kế W1-08 (Tuan1/08_TroChoiTruyTim_StateMachine.md).
    /// Quét đúng hiện vật là mở khóa ngay; câu đố là phần thêm, không bắt buộc (làm từ bảng thông tin).
    /// Lớp C# thuần (không phụ thuộc giao diện, Vuforia) nên test được trong Editor.
    /// Giao diện trò chơi sẽ lắng nghe <see cref="StateChanged"/> (tuần 5).
    /// </summary>
    public class HuntStateMachine
    {
        public HuntState State { get; private set; } = HuntState.Idle;
        public ArtifactData Target { get; private set; }   // hiện vật cần tìm ở bước hiện tại
        public ArtifactData LastScanned { get; private set; }
        public int Step => ProgressManager.HuntStep;          // 0-based
        public int TotalSteps => steps.Count;

        public event Action<HuntState, HuntState> StateChanged; // (cũ, mới)
        public event Action<string> BadgeAwarded;

        readonly List<ArtifactData> steps;

        public HuntStateMachine() : this(ArtifactRegistry.Core.OrderBy(a => a.order)) { }
        public HuntStateMachine(IEnumerable<ArtifactData> orderedSteps) { steps = orderedSteps.ToList(); }

        /// <summary>Ngưỡng qua câu đố: đúng ít nhất một nửa số câu (trẻ em 3 câu cần đúng 2).</summary>
        public static bool Passed(int correct, int total) => total <= 0 || correct * 2 >= total;

        // ---------------- chuyển trạng thái ----------------
        /// <summary>Bắt đầu hoặc tiếp tục từ bước đã lưu.</summary>
        public void Start()
        {
            if (ProgressManager.HuntCompleted || Step >= steps.Count)
            {
                ProgressManager.CompleteHunt(); // thoát app ngay sau khi tìm ra hiện vật cuối
                Go(HuntState.Completed);
                return;
            }
            Target = steps[Step];
            Go(HuntState.ShowClue);
        }

        public void AcknowledgeClue() { if (State == HuntState.ShowClue) Go(HuntState.WaitForScan); }

        /// <summary>
        /// Gọi khi camera thấy một thẻ. Chỉ nhận khi đang chờ quét; đang báo sai thì phải bấm "Tìm lại" trước.
        /// Quét lại thẻ đã tìm thấy ở bước trước cũng là chưa đúng (xem <see cref="LastAlreadyFound"/>).
        /// </summary>
        public void OnScanned(ArtifactData a)
        {
            if (a == null || State != HuntState.WaitForScan) return;
            LastScanned = a;
            if (a == Target) Reward(); else Go(HuntState.WrongTarget);
        }

        /// <summary>Thẻ vừa quét là hiện vật đã tìm thấy ở bước trước.</summary>
        public bool LastAlreadyFound { get { int k = steps.IndexOf(LastScanned); return k >= 0 && k < Step; } }

        public void CloseWrongTarget() { if (State == HuntState.WrongTarget) Go(HuntState.WaitForScan); }

        /// <summary>Quét đúng: mở khóa hiện vật, trao huy hiệu, lưu bước.</summary>
        void Reward()
        {
            ProgressManager.Unlock(Target);
            Award(Badges.ArtifactPrefix + Target.id);
            if (steps.Where(s => s.zone == Target.zone).All(s => ProgressManager.HasBadge(Badges.ArtifactPrefix + s.id)))
                Award(Badges.ZoneBadge(Target.zone));
            ProgressManager.HuntStep = Step + 1;
            Go(HuntState.Reward);
        }

        /// <summary>Từ Reward: sang gợi ý tiếp theo hoặc hoàn thành.</summary>
        public void Continue()
        {
            if (State != HuntState.Reward) return;
            if (Step >= steps.Count)
            {
                ProgressManager.CompleteHunt();
                Target = null;
                Go(HuntState.Completed);
            }
            else
            {
                Target = steps[Step];
                Go(HuntState.ShowClue);
            }
        }

        /// <summary>Chơi lại từ đầu (xóa tiến độ).</summary>
        public void Restart()
        {
            ProgressManager.ResetAll();
            Target = null;
            Go(HuntState.Idle);
        }

        void Award(string id) { if (ProgressManager.AwardBadge(id)) BadgeAwarded?.Invoke(id); }

        void Go(HuntState next)
        {
            var prev = State;
            State = next;
            EvalLog.Write("hunt_" + next.ToString().ToLowerInvariant(),
                          next == HuntState.WrongTarget ? LastScanned?.id : Target?.id, $"step {Step + 1}/{TotalSteps}");
            StateChanged?.Invoke(prev, next);
        }
    }
}
