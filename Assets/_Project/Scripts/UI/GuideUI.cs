using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Hướng dẫn nhanh 3 bước ở màn quét, thêm sau nhận xét "hơi khó thao tác" của đợt đánh giá đầu:
    /// đưa thẻ vào khung; xoay, phóng to, chạm chấm vàng; thuyết minh, câu đố, truy tìm.
    /// Tự hiện ở lần đầu vào màn quét, bấm nút "?" để xem lại. Đang mở thì tạm dừng quét (ExhibitEvents.SetPaused),
    /// đóng lại thì trả về đúng trạng thái trước đó. Tự dựng giao diện trong canvas của GameObject chứa nó.
    /// </summary>
    public class GuideUI : MonoBehaviour
    {
        const string Pref = "mc.guideSeen";

        static readonly string[] Titles = { "Đưa thẻ vào khung", "Khám phá hiện vật", "Nghe, đố vui, truy tìm" };

        readonly GameObject[] pages = new GameObject[3];
        readonly Image[] dots = new Image[3];
        GameObject root;
        Text step, title;
        Button next, skip;
        int page;
        float turnedAt;
        bool pausedBefore;
        ArtifactData keepBefore;

        /// <summary>Chạm hai lần liền nhau (trẻ em hay làm) chỉ tính một lần, để không nhảy cóc trang. Kiểm thử đặt số âm để bỏ qua.</summary>
        [System.NonSerialized] public float minPageSeconds = 0.4f;

        public bool IsOpen => root && root.activeSelf;

        /// <summary>Đã xem hoặc đã bỏ qua hướng dẫn trên máy này.</summary>
        public static bool Seen => PlayerPrefs.GetInt(Pref, 0) == 1;

        /// <summary>Cho hiện lại ở lần vào màn quét kế tiếp (khi xóa tiến độ để đổi người thử).</summary>
        public static void Forget() { PlayerPrefs.DeleteKey(Pref); PlayerPrefs.Save(); }

        void Awake() => Build();
        void Start() { if (!Seen) Open(); }

        // ---------------- dựng giao diện ----------------
        void Build()
        {
            var help = UIFactory.Button("GuideButton", transform, "?", 52);
            UIFactory.Place((RectTransform)help.transform, 0.60f, 0.905f, 0.70f, 0.965f);
            help.onClick.AddListener(Open);

            var dim = UIFactory.Panel("Guide", transform, new Color(0, 0, 0, 0.75f)); // phủ kín, chặn chạm vào phần bên dưới
            UIFactory.Place(dim.rectTransform, 0, 0, 1, 1);
            root = dim.gameObject;

            var card = UIFactory.Panel("GuideCard", dim.transform, new Color32(0x14, 0x0E, 0x0A, 0xFA));
            UIFactory.Place(card.rectTransform, 0.05f, 0.19f, 0.95f, 0.81f);
            step = UIFactory.Label("Step", card.transform, "", 32, new Color(1, 1, 1, 0.7f));
            UIFactory.Place(step.rectTransform, 0.06f, 0.925f, 0.94f, 0.975f);
            title = UIFactory.Label("Title", card.transform, "", 56, UIFactory.Accent, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, 0.05f, 0.835f, 0.95f, 0.925f);

            for (int i = 0; i < pages.Length; i++)
            {
                var p = UIFactory.Rect("Page" + (i + 1), card.transform);
                UIFactory.Place(p, 0.05f, 0.20f, 0.95f, 0.825f);
                pages[i] = p.gameObject;
            }

            // Bước 1: thẻ nằm trong khung vàng, mô hình đứng trên thẻ
            var frame = UIFactory.Rect("Frame", pages[0].transform);
            UIFactory.Place(frame, 0.08f, 0.36f, 0.92f, 0.98f);
            UiTheme.AddCorners(frame, 80, 9);
            var pic = Picture(frame, "step1", Color.white);
            UIFactory.Place((RectTransform)pic.transform, 0.06f, 0.05f, 0.94f, 0.95f);
            var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1.25f;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var how = UIFactory.Label("Text", pages[0].transform,
                "Đặt thẻ lên bàn, để cả tấm thẻ nằm trong khung vàng. Hiện vật sẽ hiện ngay trên thẻ.", 42, Color.white);
            UIFactory.Place(how.rectTransform, 0.02f, 0f, 0.98f, 0.31f);

            // Bước 2: thao tác với mô hình
            const float tall = 0.335f, compact = 0.29f;
            Row(1, 0, tall, "swipe", "Vuốt để xoay", "Vuốt ngang để xem mặt sau, vuốt dọc để nghiêng.");
            Row(1, 1, tall, "pinch", "Hai ngón để phóng to", "Tách hai ngón ra để phóng to, chụm lại để thu nhỏ.");
            Row(1, 2, tall, "tap", "Chạm chấm vàng", "Mỗi chấm kể về một chi tiết. Chạm cả vào trống, chuông, đèn để nghe tiếng, thắp lửa.");

            // Bước 3: các nút trên màn hình
            Row(2, 0, compact, "listen", "Thuyết minh", "Nghe kể về hiện vật theo độ tuổi của bạn.");
            Row(2, 1, compact, "quiz", "Câu đố", "Trả lời vài câu ngắn, có giải thích ngay.");
            Row(2, 2, compact, "hunt", "Truy tìm", "Tìm cổ vật theo gợi ý và nhận huy hiệu.");
            var again = UIFactory.Label("Again", pages[2].transform, "Xem lại hướng dẫn: bấm nút ? ở phía trên.", 34, new Color(1, 1, 1, 0.75f), FontStyle.Italic);
            UIFactory.Place(again.rectTransform, 0f, 0f, 1f, 0.11f);

            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = UIFactory.Panel("Dot", card.transform, Color.white);
                dots[i].sprite = UiTheme.Circle;
                dots[i].raycastTarget = false;
                var rt = dots[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.17f);
                rt.sizeDelta = new Vector2(20, 20);
                rt.anchoredPosition = new Vector2((i - 1) * 44, 0);
            }

            skip = UIFactory.Button("Skip", card.transform, "Bỏ qua", 44);
            skip.image.color = UIFactory.Locked;
            UIFactory.Place((RectTransform)skip.transform, 0.06f, 0.035f, 0.48f, 0.135f);
            skip.onClick.AddListener(() => Close("skip"));
            next = UIFactory.Button("Next", card.transform, "Tiếp", 44);
            next.onClick.AddListener(Next);

            UiTheme.Apply(root.transform); // áp giao diện ngay, không chờ ThemeRunner, để lần đầu mở không bị nháy
            root.SetActive(false);
        }

        /// <summary>Một dòng: biểu tượng tròn bên trái, tên thao tác và giải thích ngắn bên phải.</summary>
        void Row(int p, int i, float height, string icon, string name, string text)
        {
            float top = 1f - i * height;
            var row = UIFactory.Rect("Row" + (i + 1), pages[p].transform);
            UIFactory.Place(row, 0f, top - height + 0.015f, 1f, top);
            var disc = UIFactory.Panel("Icon", row, UIFactory.ButtonColor);
            disc.sprite = UiTheme.Circle;
            var rt = disc.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(150, 150);
            UIFactory.Place((RectTransform)Picture(disc.transform, icon, Color.white).transform, 0.2f, 0.2f, 0.8f, 0.8f);
            var head = UIFactory.Label("Name", row, name, 44, UIFactory.Accent, FontStyle.Bold, TextAnchor.LowerLeft);
            UIFactory.Place(head.rectTransform, 0.235f, 0.62f, 1f, 0.96f);
            var body = UIFactory.Label("Text", row, text, 37, Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
            UIFactory.Place(body.rectTransform, 0.235f, 0f, 1f, 0.60f);
        }

        static RawImage Picture(Transform parent, string file, Color color)
        {
            var img = UIFactory.Rect("Picture", parent).gameObject.AddComponent<RawImage>();
            img.texture = Resources.Load<Texture2D>("Guide/" + file);
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // ---------------- mở, lật trang, đóng ----------------
        public void Open()
        {
            if (IsOpen) return;
            pausedBefore = ExhibitEvents.Paused;
            keepBefore = ExhibitEvents.PauseKeep;
            Show(0);
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            ExhibitEvents.SetPaused(true);
        }

        void Show(int p)
        {
            page = p;
            turnedAt = Time.unscaledTime;
            bool last = p == pages.Length - 1;
            step.text = $"Hướng dẫn nhanh · {p + 1}/{pages.Length}";
            title.text = Titles[p];
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == p);
                dots[i].color = i == p ? UIFactory.Accent : new Color(1, 1, 1, 0.3f);
            }
            skip.gameObject.SetActive(!last);
            UIFactory.SetLabel(next, last ? "Bắt đầu" : "Tiếp");
            UIFactory.Place((RectTransform)next.transform, last ? 0.25f : 0.52f, 0.035f, last ? 0.75f : 0.94f, 0.135f);
        }

        void Next()
        {
            if (Time.unscaledTime - turnedAt < minPageSeconds) return;
            if (page + 1 < pages.Length) Show(page + 1);
            else Close("done");
        }

        void Close(string how)
        {
            root.SetActive(false);
            PlayerPrefs.SetInt(Pref, 1);
            PlayerPrefs.Save();
            EvalLog.Write("guide", "", $"{how} {page + 1}/{pages.Length}");
            var hunt = GetComponent<HuntUI>();
            if (pausedBefore) ExhibitEvents.SetPaused(true, keepBefore); // bảng của trò chơi vẫn đang mở bên dưới
            else if (hunt) hunt.ResumeScan();
            else ExhibitEvents.SetPaused(false);
        }
    }
}
