using System.Collections.Generic;
using System.Linq;
using MuseumCompanion.Core;
using MuseumCompanion.Game;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Giao diện trò chơi truy tìm "Hành trình nhà khảo cổ" trong scene ARScan.
    /// Lắng nghe HuntStateMachine.StateChanged và hiện: thẻ gợi ý, thanh nhiệm vụ, bảng báo tìm sai,
    /// màn tìm thấy (huy hiệu) và màn hoàn thành. Đang mở bảng nào thì tạm dừng quét; bấm nút trên bảng mới quét tiếp.
    /// Tự dựng giao diện trong canvas của GameObject chứa nó; cần QuizUI trên cùng canvas.
    /// </summary>
    public class HuntUI : MonoBehaviour
    {
        HuntStateMachine hunt;
        QuizUI quiz;
        readonly HashSet<ArtifactData> visible = new HashSet<ArtifactData>();
        readonly List<string> newBadges = new List<string>();

        /// <summary>
        /// Thẻ vừa xử lý (báo sai hoặc vừa tìm thấy) còn nằm trong khung hình: không báo lại cho đến khi ra khỏi khung hình
        /// lâu hơn reseeDelay. Giá trị: thời điểm ra khỏi khung hình, -1 nếu vẫn đang thấy.
        /// </summary>
        readonly Dictionary<ArtifactData, float> handled = new Dictionary<ArtifactData, float>();
        float reseeDelay = 1f;
        bool resuming;

        Button toggleButton, barButton, nextButton, primary, secondary;
        Text barText, popupTitle, popupBody;
        GameObject popup;
        System.Action onPrimary, onSecondary;
        bool reviewingClue;

        public bool Active { get; private set; }
        public HuntStateMachine Machine => hunt;

        void Awake()
        {
            quiz = GetComponentInChildren<QuizUI>(true);
            Build();
            hunt = new HuntStateMachine();
            hunt.StateChanged += OnStateChanged;
            hunt.BadgeAwarded += id => newBadges.Add(id);
            SetActive(false);
        }

        void OnEnable()
        {
            ExhibitEvents.Seen += OnSeen;
            ExhibitEvents.Unseen += OnUnseen;
        }

        void OnDisable()
        {
            ExhibitEvents.Seen -= OnSeen;
            ExhibitEvents.Unseen -= OnUnseen;
        }

        void OnDestroy() { DiscoveryRecorder.Suspended = false; ExhibitEvents.ClearPause(); }

        // ---------------- dựng giao diện ----------------
        void Build()
        {
            toggleButton = UIFactory.Button("HuntToggle", transform, "Truy tìm", 38);
            UIFactory.Place((RectTransform)toggleButton.transform, 0.72f, 0.835f, 0.97f, 0.895f);
            toggleButton.onClick.AddListener(() => SetActive(!Active));

            barButton = UIFactory.Button("HuntBar", transform, "", 34);
            UIFactory.Place((RectTransform)barButton.transform, 0.03f, 0.82f, 0.70f, 0.895f);
            barButton.image.color = new Color32(0x2B, 0x1E, 0x16, 0xE6);
            barText = barButton.GetComponentInChildren<Text>();
            barText.fontStyle = FontStyle.Normal;
            barText.supportRichText = true;
            barButton.onClick.AddListener(ReviewClue);

            nextButton = UIFactory.Button("HuntNextButton", transform, "Gợi ý tiếp theo", 44);
            UIFactory.Place((RectTransform)nextButton.transform, 0.15f, 0.44f, 0.85f, 0.51f);
            nextButton.image.color = new Color32(0xC9, 0x8A, 0x1B, 0xFF);
            nextButton.onClick.AddListener(() => hunt.Continue());

            var bg = UIFactory.Panel("HuntPopup", transform, new Color32(0x14, 0x0E, 0x0A, 0xF5));
            UIFactory.Place(bg.rectTransform, 0.05f, 0.28f, 0.95f, 0.80f);
            popup = bg.gameObject;
            popupTitle = UIFactory.Label("Title", bg.transform, "", 50, UIFactory.Accent, FontStyle.Bold);
            UIFactory.Place(popupTitle.rectTransform, 0.05f, 0.80f, 0.95f, 0.96f);
            popupBody = UIFactory.Label("Body", bg.transform, "", 40, Color.white);
            popupBody.supportRichText = true;
            UIFactory.Place(popupBody.rectTransform, 0.07f, 0.24f, 0.93f, 0.79f);
            primary = UIFactory.Button("Primary", bg.transform, "", 42);
            UIFactory.Place((RectTransform)primary.transform, 0.52f, 0.05f, 0.94f, 0.19f);
            primary.onClick.AddListener(() => onPrimary?.Invoke());
            secondary = UIFactory.Button("Secondary", bg.transform, "", 42);
            UIFactory.Place((RectTransform)secondary.transform, 0.06f, 0.05f, 0.48f, 0.19f);
            secondary.image.color = UIFactory.Locked;
            secondary.onClick.AddListener(() => onSecondary?.Invoke());
        }

        void ShowPopup(string title, string body, string primaryLabel, System.Action primaryAction,
                       string secondaryLabel = null, System.Action secondaryAction = null, ArtifactData keepModel = null)
        {
            popupTitle.text = title;
            popupBody.text = body;
            UIFactory.SetLabel(primary, primaryLabel);
            onPrimary = primaryAction;
            bool two = !string.IsNullOrEmpty(secondaryLabel);
            secondary.gameObject.SetActive(two);
            UIFactory.Place((RectTransform)primary.transform, two ? 0.52f : 0.25f, 0.05f, two ? 0.94f : 0.75f, 0.19f);
            if (two) UIFactory.SetLabel(secondary, secondaryLabel);
            onSecondary = secondaryAction;
            popup.SetActive(true);
            popup.transform.SetAsLastSibling();
            ExhibitEvents.SetPaused(true, keepModel);
        }

        /// <summary>Đóng bảng và quét tiếp. Thẻ vừa xử lý còn trong khung hình thì chưa tính lại.</summary>
        void HidePopup()
        {
            popup.SetActive(false);
            if (!ExhibitEvents.Paused) return;
            if (hunt.LastScanned != null) handled[hunt.LastScanned] = -1f;
            ResumeScan();
        }

        /// <summary>
        /// Hết tạm dừng: các thẻ còn trong khung hình phát lại Seen, xét chung một lượt ở CheckVisible (ưu tiên thẻ cần tìm);
        /// thẻ đã ra khỏi khung hình thì lần sau quét lại được báo như mới. GuideUI cũng gọi khi đóng hướng dẫn.
        /// </summary>
        public void ResumeScan()
        {
            resuming = true;
            ExhibitEvents.SetPaused(false);
            resuming = false;
            foreach (var a in handled.Keys.Where(a => !visible.Contains(a)).ToList()) handled.Remove(a);
        }

        // ---------------- bật/tắt chế độ ----------------
        public void SetActive(bool on)
        {
            Active = on;
            DiscoveryRecorder.Suspended = on;
            UIFactory.SetLabel(toggleButton, on ? "Thoát truy tìm" : "Truy tìm");
            barButton.gameObject.SetActive(on);
            nextButton.gameObject.SetActive(false);
            HidePopup();
            if (on) hunt.Start();
        }

        // ---------------- phản ứng theo trạng thái ----------------
        void OnStateChanged(HuntState prev, HuntState next)
        {
            if (!Active) return;
            nextButton.gameObject.SetActive(next == HuntState.Reward);
            UpdateBar();
            switch (next)
            {
                case HuntState.Idle:
                    hunt.Start();
                    break;
                case HuntState.ShowClue:
                    ShowClue(false);
                    break;
                case HuntState.WaitForScan:
                    HidePopup();
                    CheckVisible(); // thẻ cần tìm có thể đang nằm sẵn trong khung hình
                    break;
                case HuntState.WrongTarget:
                    ShowWrong();
                    Fx.Wrong();
                    break;
                case HuntState.Reward:
                    ShowReward();
                    break;
                case HuntState.Completed:
                    ShowCompleted();
                    break;
            }
        }

        void UpdateBar()
        {
            int total = hunt.TotalSteps;
            switch (hunt.State)
            {
                case HuntState.Completed:
                    barText.text = $"<b>Hoàn thành {total}/{total}</b> · chạm để xem huy hiệu"; break;
                case HuntState.Reward:
                    barText.text = $"<b>Bước {hunt.Step}/{total}</b> · đã tìm thấy"; break;
                default:
                    barText.text = $"<b>Bước {hunt.Step + 1}/{total}</b> · chạm để xem gợi ý"; break;
            }
        }

        void ShowWrong()
        {
            string name = $"<b>{hunt.LastScanned.displayName}</b>";
            string body = hunt.LastAlreadyFound
                ? $"Bạn đã tìm thấy {name} rồi. Hãy tìm hiện vật khác theo gợi ý nhé."
                : $"Đây là {name}, chưa phải hiện vật trong gợi ý.";
            ShowPopup("Chưa đúng rồi!", body + "\n\n<size=34>Bấm Tìm lại để tiếp tục quét thẻ.</size>",
                "Tìm lại", hunt.CloseWrongTarget, "Xem gợi ý", () => ShowClue(true));
        }

        void ShowClue(bool review)
        {
            reviewingClue = review;
            var t = hunt.Target;
            if (t == null) return;
            string zone = MuseumCompanion.Game.Badges.ZoneName(t.zone);
            ShowPopup($"Gợi ý {hunt.Step + 1}/{hunt.TotalSteps}",
                $"<i>{t.clue.Get(AgeModeManager.Current)}</i>\n\n<size=34>Tìm ở {zone}, rồi hướng camera vào thẻ của hiện vật.</size>",
                "Bắt đầu tìm", () =>
                {
                    if (hunt.State == HuntState.WrongTarget) hunt.CloseWrongTarget();
                    else if (reviewingClue) { HidePopup(); CheckVisible(); }
                    else hunt.AcknowledgeClue();
                });
        }

        void ReviewClue()
        {
            if (!Active) return;
            if (hunt.State == HuntState.Completed) { ShowCompleted(); return; }
            if (hunt.State == HuntState.ShowClue) { ShowClue(false); return; }
            if (hunt.State == HuntState.Reward) { ShowReward(); return; }
            ShowClue(true);
        }

        void ShowReward()
        {
            var t = hunt.Target;
            string body = $"Đúng là <b>{t.displayName}</b>! Hiện vật đã được mở khóa.";
            if (newBadges.Count > 0)
                body += "\n\nHuy hiệu mới:\n" + string.Join("\n", newBadges.Select(b => $"<color=#F2C94C>+ {Badges.Title(b)}</color>"));
            body += "\n\n<size=34>Bấm Khám phá để xoay mô hình và chạm các điểm vàng. Muốn thử sức thì làm thêm câu đố ở bảng thông tin.</size>";
            newBadges.Clear();
            bool last = hunt.Step >= hunt.TotalSteps;
            string nextLabel = last ? "Hoàn thành" : "Gợi ý tiếp theo";
            UIFactory.SetLabel(nextButton, nextLabel);
            ShowPopup("Tìm thấy rồi!", body, nextLabel, hunt.Continue, "Khám phá", HidePopup, t);
        }

        void ShowCompleted()
        {
            var earned = ProgressManager.Data.badges;
            string body = $"Bạn đã đi hết hành trình nhà khảo cổ: {hunt.TotalSteps} hiện vật, {earned.Count} huy hiệu.";
            var special = Badges.Special.Where(ProgressManager.HasBadge).Select(b => $"<color=#F2C94C>+ {Badges.Title(b)}</color>").ToList();
            special.AddRange(newBadges.Where(b => !Badges.Special.Contains(b) && !b.StartsWith(Badges.ArtifactPrefix)).Select(Badges.Title));
            newBadges.Clear();
            if (special.Count > 0) body += "\n\n" + string.Join("\n", special);
            ShowPopup("Hoàn thành hành trình!", body, "Bộ sưu tập", SceneFlow.GoToCollection, "Chơi lại", () => { HidePopup(); hunt.Restart(); });
        }

        // ---------------- quét thẻ ----------------
        void OnSeen(ArtifactData a)
        {
            visible.Add(a);
            if (handled.TryGetValue(a, out float left))
            {
                if (left >= 0f && Time.unscaledTime - left > reseeDelay) handled.Remove(a);
                else handled[a] = -1f;
            }
            if (!resuming) CheckVisible();
        }

        void OnUnseen(ArtifactData a)
        {
            visible.Remove(a);
            if (!ExhibitEvents.Paused && handled.ContainsKey(a)) handled[a] = Time.unscaledTime;
        }

        bool QuizOpen => quiz && quiz.IsOpen;

        /// <summary>Xét các thẻ đang thấy: ưu tiên thẻ cần tìm, sau đó mới đến thẻ sai chưa báo.</summary>
        void CheckVisible()
        {
            if (!Active || hunt.State != HuntState.WaitForScan || ExhibitEvents.Paused || QuizOpen) return;
            if (visible.Contains(hunt.Target)) { hunt.OnScanned(hunt.Target); return; }
            var wrong = visible.FirstOrDefault(a => !handled.ContainsKey(a));
            if (wrong != null) hunt.OnScanned(wrong);
        }

        void Update() => CheckVisible(); // thẻ xuất hiện lúc đang mở câu đố
    }
}
