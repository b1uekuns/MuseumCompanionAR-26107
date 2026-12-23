using System.Linq;
using MuseumCompanion.Core;
using MuseumCompanion.Game;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Màn Bộ sưu tập (scene Collection): danh sách hiện vật theo 2 khu, trạng thái đã khám phá,
    /// kết quả câu đố tốt nhất, số huy hiệu. Chạm vào hiện vật đã khám phá để đọc lại nội dung theo độ tuổi.
    /// Toàn bộ giao diện được dựng lúc chạy từ ArtifactRegistry + ProgressManager.
    /// </summary>
    public class CollectionUI : MonoBehaviour
    {
        Text summary;
        RectTransform list;
        GameObject detail;
        Text detailTitle, detailPeriod, detailBody;
        Button resetButton;
        float resetArmedUntil;

        void Start()
        {
            var canvas = UIFactory.CreateCanvas("CollectionCanvas");
            var bg = UIFactory.Panel("Background", canvas.transform, new Color32(0x2B, 0x1E, 0x16, 0xFF));
            UIFactory.Place(bg.rectTransform, 0, 0, 1, 1);

            var title = UIFactory.Label("Title", bg.transform, "BỘ SƯU TẬP", 64, UIFactory.Accent, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, 0.05f, 0.92f, 0.95f, 0.98f);
            summary = UIFactory.Label("Summary", bg.transform, "", 36, Color.white);
            UIFactory.Place(summary.rectTransform, 0.05f, 0.85f, 0.95f, 0.92f);

            var timeline = UIFactory.Button("Primary_Timeline", bg.transform, "Dòng thời gian", 40);
            UIFactory.Place((RectTransform)timeline.transform, 0.05f, 0.775f, 0.95f, 0.84f);
            timeline.onClick.AddListener(() => TimelineUI.Open(bg.transform));

            list = UIFactory.ScrollList("List", bg.transform, 18);
            UIFactory.Place((RectTransform)list.parent, 0.05f, 0.14f, 0.95f, 0.76f);

            var scan = UIFactory.Button("ScanButton", bg.transform, "Quét thẻ", 42);
            UIFactory.Place((RectTransform)scan.transform, 0.05f, 0.04f, 0.35f, 0.11f);
            scan.onClick.AddListener(SceneFlow.GoToScan);
            var home = UIFactory.Button("HomeButton", bg.transform, "Đổi độ tuổi", 42);
            UIFactory.Place((RectTransform)home.transform, 0.37f, 0.04f, 0.67f, 0.11f);
            home.onClick.AddListener(SceneFlow.GoToMainMenu);
            resetButton = UIFactory.Button("ResetButton", bg.transform, "Xóa tiến độ", 38);
            UIFactory.Place((RectTransform)resetButton.transform, 0.69f, 0.04f, 0.95f, 0.11f);
            resetButton.image.color = UIFactory.Locked;
            resetButton.onClick.AddListener(OnReset);

            BuildDetail(bg.transform);
            Rebuild();
        }

        void OnEnable() { ProgressManager.ProgressReset += Rebuild; }
        void OnDisable() { ProgressManager.ProgressReset -= Rebuild; }

        void Update()
        {
            if (resetArmedUntil > 0 && Time.unscaledTime > resetArmedUntil)
            {
                resetArmedUntil = 0;
                UIFactory.SetLabel(resetButton, "Xóa tiến độ");
            }
        }

        /// <summary>Bấm 2 lần trong 3 giây mới xóa (dùng khi đổi người thử ở buổi đánh giá); hướng dẫn nhanh cũng hiện lại cho người mới.</summary>
        void OnReset()
        {
            if (resetArmedUntil > 0) { resetArmedUntil = 0; UIFactory.SetLabel(resetButton, "Xóa tiến độ"); ProgressManager.ResetAll(); GuideUI.Forget(); return; }
            resetArmedUntil = Time.unscaledTime + 3f;
            UIFactory.SetLabel(resetButton, "Bấm lần nữa");
        }

        void Rebuild()
        {
            if (list == null) return;
            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);

            int coreTotal = 0, coreFound = 0;
            foreach (var a in ArtifactRegistry.Core) { coreTotal++; if (ProgressManager.IsUnlocked(a.id)) coreFound++; }
            summary.text = $"Đã khám phá {coreFound}/{coreTotal} hiện vật bắt buộc · Huy hiệu: {ProgressManager.Data.badges.Count}\n" +
                           $"Độ tuổi: {AgeModeManager.DisplayName(AgeModeManager.Current)}";

            AddBadges();
            foreach (MuseumZone z in System.Enum.GetValues(typeof(MuseumZone)))
            {
                AddZoneHeader(Badges.ZoneName(z));
                foreach (var a in ArtifactRegistry.InZone(z)) AddRow(a);
            }
        }

        /// <summary>Dải huy hiệu: 3 huy hiệu lớn (đạt thì sáng, chưa đạt thì xám) và số huy hiệu hiện vật.</summary>
        void AddBadges()
        {
            AddZoneHeader("Huy hiệu");
            var row = UIFactory.Rect("Badges", list);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 360;
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 16; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            foreach (var id in Badges.Special)
            {
                bool has = ProgressManager.HasBadge(id);
                var cell = UIFactory.Panel($"Badge_{id}", row, has ? new Color32(0x8C, 0x5A, 0x2B, 0xFF) : (Color)UIFactory.Locked);
                // huy chương: đĩa vàng có họa tiết trống đồng (chưa đạt thì xám, mờ)
                var disc = UIFactory.Panel("Medal", cell.transform, has ? (Color)UiTheme.Gold : new Color(1, 1, 1, 0.18f));
                disc.sprite = UiTheme.Circle; disc.preserveAspect = true; disc.raycastTarget = false;
                UIFactory.Place(disc.rectTransform, 0.22f, 0.52f, 0.78f, 0.95f);
                var face = UIFactory.Panel("Face", disc.transform, has ? (Color)UiTheme.Dark : new Color(1, 1, 1, 0.35f));
                face.sprite = UiTheme.DrumFace; face.preserveAspect = true; face.raycastTarget = false;
                UIFactory.Place(face.rectTransform, 0.1f, 0.1f, 0.9f, 0.9f);
                var t = UIFactory.Label("Text", cell.transform, "", 30, has ? Color.white : new Color(1, 1, 1, 0.6f));
                UIFactory.Place(t.rectTransform, 0.05f, 0.03f, 0.95f, 0.50f);
                t.supportRichText = true;
                t.text = $"<b>{Badges.Title(id)}</b>\n<size=24>{(has ? "Đã đạt" : Badges.Description(id))}</size>";
            }
            int total = ArtifactRegistry.All.Count;
            int artifactBadges = ArtifactRegistry.All.Count(a => ProgressManager.HasBadge(Badges.ArtifactPrefix + a.id));
            var line = UIFactory.Label("ArtifactBadges", list, $"Huy hiệu hiện vật: {artifactBadges}/{total}",
                                       34, Color.white, FontStyle.Italic, TextAnchor.MiddleLeft);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
        }

        void AddZoneHeader(string text)
        {
            var t = UIFactory.Label("Zone", list, text, 40, UIFactory.Accent, FontStyle.Bold, TextAnchor.MiddleLeft);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
        }

        void AddRow(ArtifactData a)
        {
            bool found = ProgressManager.IsUnlocked(a.id);
            var b = UIFactory.Button($"Row_{a.id}", list, "", 40);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 150;
            b.image.color = found ? UIFactory.ButtonColor : UIFactory.Locked;
            var label = b.GetComponentInChildren<Text>();
            label.alignment = TextAnchor.MiddleLeft;
            label.fontStyle = FontStyle.Normal;
            string code = a.targetName != null && a.targetName.Length >= 3 ? a.targetName.Substring(0, 3) : "";
            var best = ProgressManager.BestQuiz(a.id);
            string status = found ? "Đã khám phá" : "Chưa khám phá";
            if (best != null) status += $" · Câu đố {best.correct}/{best.total}";
            if (!a.isCore) status += " · làm thêm";
            label.text = $"<b>{code} · {(found ? a.displayName : "???")}</b>\n<size=32>{status}</size>";
            label.supportRichText = true;
            b.interactable = found;
            b.onClick.AddListener(() => ShowDetail(a));
        }

        void BuildDetail(Transform parent)
        {
            var img = UIFactory.Panel("Detail", parent, new Color32(0x14, 0x0E, 0x0A, 0xF8));
            UIFactory.Place(img.rectTransform, 0, 0, 1, 1);
            detailTitle = UIFactory.Label("Title", img.transform, "", 58, UIFactory.Accent, FontStyle.Bold);
            UIFactory.Place(detailTitle.rectTransform, 0.05f, 0.86f, 0.95f, 0.96f);
            detailPeriod = UIFactory.Label("Period", img.transform, "", 38, Color.white, FontStyle.Italic);
            UIFactory.Place(detailPeriod.rectTransform, 0.05f, 0.79f, 0.95f, 0.86f);
            detailBody = UIFactory.Label("Body", img.transform, "", 40, Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
            UIFactory.Place(detailBody.rectTransform, 0.07f, 0.16f, 0.93f, 0.77f);
            var close = UIFactory.Button("Close", img.transform, "Đóng", 44);
            UIFactory.Place((RectTransform)close.transform, 0.3f, 0.04f, 0.7f, 0.11f);
            close.onClick.AddListener(() => detail.SetActive(false));
            detail = img.gameObject;
            detail.SetActive(false);
        }

        void ShowDetail(ArtifactData a)
        {
            detailTitle.text = a.displayName;
            detailPeriod.text = a.period;
            detailBody.text = a.GetDescription(AgeModeManager.Current) + (string.IsNullOrEmpty(a.origin) ? "" : "\n\n" + a.origin);
            detail.SetActive(true);
        }
    }
}
