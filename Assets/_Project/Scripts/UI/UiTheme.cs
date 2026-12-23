using System.Collections.Generic;
using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Giao diện thống nhất cho toàn app, áp lúc chạy lên mọi Canvas (cả phần dựng sẵn trong scene lẫn phần tạo bằng UIFactory):
    /// góc bo tròn, font Be Vietnam Pro (OFL, Resources/Fonts), đổ bóng và hiệu ứng nhấn cho nút, popup hiện mượt,
    /// họa tiết mặt trống đồng ở màn chính, khung ngắm ở màn quét, huy chương khi nhận thưởng.
    /// Không đổi logic hay bố cục; chỉ thêm lớp trang trí.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color Dark = new Color32(0x1E, 0x14, 0x0E, 0xFF);
        public static readonly Color Gold = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        public static readonly Color GoldDeep = new Color32(0xC9, 0x8A, 0x1B, 0xFF);

        static Font _regular, _bold;
        public static Font Regular => _regular ? _regular : (_regular = Resources.Load<Font>("Fonts/BeVietnamPro-Regular"));
        public static Font Bold => _bold ? _bold : (_bold = Resources.Load<Font>("Fonts/BeVietnamPro-Bold"));

        static Sprite _rounded, _circle, _drum;

        /// <summary>Hình chữ nhật bo góc 9-slice (bán kính 32 đơn vị canvas).</summary>
        public static Sprite Rounded => _rounded ? _rounded : (_rounded = MakeRounded(128, 32));
        public static Sprite Circle => _circle ? _circle : (_circle = MakeRounded(256, 128));
        /// <summary>Họa tiết mặt trống đồng: ngôi sao 14 cánh giữa các vòng tròn đồng tâm.</summary>
        public static Sprite DrumFace => _drum ? _drum : (_drum = MakeDrumFace(512));

        static Sprite MakeRounded(int size, int r)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, size - r), cy = Mathf.Clamp(y + 0.5f, r, size - r);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            int b = Mathf.Min(r + 2, size / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeDrumFace(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float c = size / 2f, R = size / 2f - 2;
            float[] rings = { 1.0f, 0.93f, 0.80f, 0.74f, 0.58f, 0.52f, 0.36f };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c, d = Mathf.Sqrt(dx * dx + dy * dy) / R;
                float a = 0;
                foreach (var rr in rings) a = Mathf.Max(a, Mathf.Clamp01(1 - Mathf.Abs(d - rr) * R / 2.2f));
                // ngôi sao 14 cánh ở giữa
                float ang = Mathf.Atan2(dy, dx), k = Mathf.Abs(Mathf.Repeat(ang * 14 / (2 * Mathf.PI), 1f) - 0.5f) * 2; // 0 ở đỉnh cánh
                float starR = Mathf.Lerp(0.30f, 0.10f, k);
                if (d < starR) a = Mathf.Max(a, Mathf.Clamp01((starR - d) * R / 1.5f));
                // vạch ngắn giữa các vòng (hoa văn răng lược)
                if (d > 0.80f && d < 0.93f && Mathf.Repeat(ang * 72 / (2 * Mathf.PI), 1f) < 0.22f) a = Mathf.Max(a, 0.8f);
                if (d > 0.58f && d < 0.74f && Mathf.Repeat(ang * 18 / (2 * Mathf.PI), 1f) < 0.10f) a = Mathf.Max(a, 0.8f);
                if (d > 1.0f) a *= Mathf.Clamp01(1 - (d - 1) * R);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        // ---------------- áp giao diện ----------------
        static readonly HashSet<Object> done = new HashSet<Object>();

        public static void Apply(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Text>(true)) StyleText(t);
            foreach (var img in root.GetComponentsInChildren<Image>(true)) StyleImage(img);
            foreach (var b in root.GetComponentsInChildren<Button>(true)) StyleButton(b);
        }

        static bool First(Object o) => done.Add(o);

        static void StyleText(Text t)
        {
            if (!First(t) || Regular == null) return;
            if (t.font != null && t.font != Regular && t.font != Bold && t.font.name != "LegacyRuntime") return; // font riêng thì giữ
            bool bold = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic;
            t.font = bold && Bold ? Bold : Regular;
            if (bold) t.fontStyle = t.fontStyle == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal;
            if (!t.GetComponent<ContentSizeFitter>() && !(t.transform.parent && t.transform.parent.GetComponent<LayoutGroup>()))
            {   // font mới rộng hơn Arial: cho phép tự thu nhỏ để không cắt chữ
                t.resizeTextForBestFit = true;
                t.resizeTextMaxSize = t.fontSize;
                bool infoBody = t.name == "Body" && t.transform.parent && t.transform.parent.name == "InfoPanel"; // đoạn dài cho người lớn, máy màn hình dài hẹp
                t.resizeTextMinSize = Mathf.Max(18, Mathf.RoundToInt(t.fontSize * (infoBody ? 0.6f : 0.7f)));
            }
        }

        static bool FullScreen(RectTransform rt) =>
            rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && rt.offsetMin == Vector2.zero && rt.offsetMax == Vector2.zero;

        static void StyleImage(Image img)
        {
            if (!First(img) || img.sprite != null || FullScreen(img.rectTransform)) return;
            img.sprite = Rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f;
            string n = img.name;
            if (n == "HuntPopup" || n == "QuizPanel" || n == "HotspotCard" || n == "InfoPanel" || n == "GuideCard")
            {
                var o = img.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.55f); o.effectDistance = new Vector2(3, -3);
                img.gameObject.AddComponent<PopIn>().slide = n == "InfoPanel";
                if (n == "InfoPanel") AddHandle(img.rectTransform);
                if (n == "HuntPopup") img.gameObject.AddComponent<PopupMedallion>();
            }
        }

        static void StyleButton(Button b)
        {
            if (!First(b)) return;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1, 1, 1, 1); cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1); cb.disabledColor = new Color(0.9f, 0.9f, 0.9f, 1f); // giữ rõ màu xanh/đỏ của đáp án sau khi đã chọn
            cb.fadeDuration = 0.08f; b.colors = cb;
            if (b.image && !FullScreen(b.image.rectTransform) && b.name != "Fps" && !b.GetComponent<Shadow>())
            {
                var s = b.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0, 0, 0, 0.35f); s.effectDistance = new Vector2(0, -6);
            }
            if (b.name != "Fps") b.gameObject.AddComponent<PressScale>();
            // nút hành động chính: vàng, chữ nâu đậm
            if (b.name == "Primary" || b.name == "HuntNextButton" || b.name == "Next")
            {
                b.image.color = Gold;
                foreach (var t in b.GetComponentsInChildren<Text>(true)) t.color = Dark;
            }
        }

        static void AddHandle(RectTransform panel)
        {
            var h = UIFactory.Panel("Handle", panel, new Color(Gold.r, Gold.g, Gold.b, 0.7f));
            h.sprite = Rounded; h.type = Image.Type.Sliced; h.pixelsPerUnitMultiplier = 4f; h.raycastTarget = false;
            var rt = h.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(140, 10); rt.anchoredPosition = new Vector2(0, -14);
            done.Add(h);
        }

        // ---------------- trang trí theo màn ----------------
        internal static void Decorate(Scene scene)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.gameObject.scene != scene) continue;
                if (scene.name == SceneFlow.MainMenu) DecorateMenu(canvas.transform);
                if (canvas.GetComponent<HuntUI>()) DecorateScan(canvas.transform);
            }
        }

        static void DecorateMenu(Transform canvas)
        {
            if (canvas.Find("DrumDecor")) return;
            foreach (var t in canvas.GetComponentsInChildren<Text>(true))
                if (t.name == "Title" && t.text == "BẢO TÀNG CỔ VẬT VIỆT NAM") t.text = "BẢO TÀNG\nCỔ VẬT VIỆT NAM";
            var d = UIFactory.Panel("DrumDecor", canvas, new Color(Gold.r, Gold.g, Gold.b, 0.10f));
            d.sprite = DrumFace; d.preserveAspect = true; d.raycastTarget = false;
            var rt = d.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.78f);
            rt.sizeDelta = new Vector2(1500, 1500); rt.SetAsFirstSibling();
            d.gameObject.AddComponent<Spin>().degPerSec = 4f;
            done.Add(d);
            var foot = UIFactory.Label("Footer", canvas, "Quét thẻ hiện vật để khám phá · Hành trình nhà khảo cổ", 30, new Color(1, 1, 1, 0.55f));
            UIFactory.Place(foot.rectTransform, 0.05f, 0.03f, 0.95f, 0.07f);
        }

        /// <summary>Bốn góc vàng của khung ngắm.</summary>
        internal static void AddCorners(RectTransform r, float length, float width)
        {
            foreach (var (ax, ay) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
            {
                for (int k = 0; k < 2; k++)
                {
                    var bar = UIFactory.Panel("Corner", r, Gold);
                    bar.sprite = Rounded; bar.type = Image.Type.Sliced; bar.pixelsPerUnitMultiplier = 6f; bar.raycastTarget = false;
                    var b = bar.rectTransform; b.anchorMin = b.anchorMax = new Vector2(ax, ay); b.pivot = new Vector2(ax, ay);
                    b.sizeDelta = k == 0 ? new Vector2(length, width) : new Vector2(width, length);
                    done.Add(bar);
                }
            }
        }

        static void DecorateScan(Transform canvas)
        {
            if (canvas.Find("ScanReticle")) return;
            var hint = canvas.Find("ScanHint") as RectTransform;
            if (hint && !canvas.Find("ScanHintBg"))
            {
                var ht = hint.GetComponent<Text>(); // hướng dẫn quét đã nằm dưới khung ngắm, thanh trên hiện tên bảo tàng
                if (ht) { ht.text = "Bảo tàng Cổ vật Việt Nam"; ht.fontSize = 36; }
                var bg = UIFactory.Panel("ScanHintBg", canvas, new Color(0.12f, 0.08f, 0.05f, 0.72f));
                bg.sprite = Rounded; bg.type = Image.Type.Sliced; bg.raycastTarget = false;
                UIFactory.Place(bg.rectTransform, hint.anchorMin.x - 0.02f, hint.anchorMin.y + 0.005f, hint.anchorMax.x, hint.anchorMax.y - 0.005f);
                bg.transform.SetSiblingIndex(hint.GetSiblingIndex());
                UIFactory.Place(hint, bg.rectTransform.anchorMin.x, bg.rectTransform.anchorMin.y, bg.rectTransform.anchorMax.x, bg.rectTransform.anchorMax.y); // chữ nằm giữa nền
                done.Add(bg);
            }
            // máy màn hình dài hẹp (9:20): chữ "Thuyết minh" không chạm mép nút
            foreach (var n in new[] { "NarrationButton", "QuizButton", "ChangeAgeButton" })
            {
                var bt = canvas.Find("InfoPanel/" + n)?.GetComponentInChildren<Text>(true);
                if (bt) bt.fontSize = bt.resizeTextMaxSize = Mathf.Min(bt.fontSize, 38);
            }
            var r = UIFactory.Rect("ScanReticle", canvas);
            UIFactory.Place(r, 0.14f, 0.40f, 0.86f, 0.74f);
            r.SetSiblingIndex(0);
            AddCorners(r, 110, 10);
            var lbl = UIFactory.Label("ReticleHint", r, "Đưa thẻ hiện vật vào trong khung", 36, Color.white);
            lbl.font = Regular ? Regular : lbl.font;
            lbl.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            var lr = lbl.rectTransform; lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(1, 0); lr.pivot = new Vector2(0.5f, 1);
            lr.sizeDelta = new Vector2(0, 70); lr.anchoredPosition = new Vector2(0, -24);
            done.Add(lbl);
            r.gameObject.AddComponent<ScanReticle>();
        }
    }

    /// <summary>Chạy nền: áp giao diện cho UI mới xuất hiện và trang trí từng màn.</summary>
    public class ThemeRunner : MonoBehaviour
    {
        float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<ThemeRunner>()) return;
            var go = new GameObject("ThemeRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<ThemeRunner>();
            SceneManager.sceneLoaded += (s, _) => UiTheme.Decorate(s);
            UiTheme.Decorate(SceneManager.GetActiveScene());
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (c.isRootCanvas) UiTheme.Apply(c.transform);
        }
    }

    /// <summary>Hiện mượt khi bật: phóng nhẹ từ 0,94 (hoặc trượt lên với bảng thông tin) và mờ dần vào.</summary>
    public class PopIn : MonoBehaviour
    {
        public bool slide;
        CanvasGroup cg; float t; Vector2 basePos; bool hasBase;

        void OnEnable()
        {
            if (!cg) cg = GetComponent<CanvasGroup>();
            if (!cg) cg = gameObject.AddComponent<CanvasGroup>();
            var rt = (RectTransform)transform;
            if (!hasBase) { basePos = rt.anchoredPosition; hasBase = true; }
            t = 0; Step();
        }

        void Update() { if (t < 1) { t += Time.unscaledDeltaTime / 0.22f; Step(); } }

        void Step()
        {
            float e = 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
            cg.alpha = e;
            var rt = (RectTransform)transform;
            if (slide) rt.anchoredPosition = basePos + new Vector2(0, -120 * (1 - e));
            else transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, e);
        }
    }

    /// <summary>Nút lún nhẹ khi nhấn.</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float target = 1;
        public void OnPointerDown(PointerEventData _) => target = 0.96f;
        public void OnPointerUp(PointerEventData _) => target = 1;
        public void OnPointerExit(PointerEventData _) => target = 1;
        void OnDisable() { target = 1; transform.localScale = Vector3.one; }
        void Update()
        {
            float s = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.5f);
            if (!Mathf.Approximately(s, transform.localScale.x)) transform.localScale = new Vector3(s, s, 1);
        }
    }

    public class Spin : MonoBehaviour
    {
        public float degPerSec = 10;
        void Update() => transform.Rotate(0, 0, -degPerSec * Time.unscaledDeltaTime);
    }

    /// <summary>Khung ngắm ở màn quét: nhấp nháy khi chưa thấy thẻ, ẩn khi đang có hiện vật.</summary>
    public class ScanReticle : MonoBehaviour
    {
        readonly HashSet<ArtifactData> visible = new HashSet<ArtifactData>();
        CanvasGroup cg;

        void Awake() { cg = gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; }
        void OnEnable() { ExhibitEvents.Found += OnFound; ExhibitEvents.Lost += OnLost; }
        void OnDisable() { ExhibitEvents.Found -= OnFound; ExhibitEvents.Lost -= OnLost; }
        void OnFound(ArtifactData a) => visible.Add(a);
        void OnLost(ArtifactData a) => visible.Remove(a);

        void Update()
        {
            float target = visible.Count == 0 ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f) : 0f;
            cg.alpha = Mathf.MoveTowards(cg.alpha, target, Time.unscaledDeltaTime * 3f);
            float s = visible.Count == 0 ? 1 + 0.02f * Mathf.Sin(Time.unscaledTime * 3f) : 1.08f;
            transform.localScale = Vector3.one * s;
        }
    }

    /// <summary>Huy chương họa tiết trống đồng ở đầu popup khi nhận thưởng / hoàn thành hành trình.</summary>
    public class PopupMedallion : MonoBehaviour
    {
        Text title; RectTransform medal;

        void Start()
        {
            title = transform.Find("Title")?.GetComponent<Text>();
            var disc = UIFactory.Panel("Medal", transform, UiTheme.GoldDeep);
            disc.sprite = UiTheme.Circle; disc.raycastTarget = false;
            medal = disc.rectTransform; medal.anchorMin = medal.anchorMax = new Vector2(0.5f, 1); medal.sizeDelta = new Vector2(130, 130);
            medal.anchoredPosition = new Vector2(0, 0);
            disc.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.6f);
            var face = UIFactory.Panel("Face", medal, UiTheme.Dark);
            face.sprite = UiTheme.DrumFace; face.raycastTarget = false;
            UIFactory.Place(face.rectTransform, 0.08f, 0.08f, 0.92f, 0.92f);
            face.gameObject.AddComponent<Spin>().degPerSec = 25;
            medal.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!title || !medal) return;
            bool on = title.text.StartsWith("Tìm thấy") || title.text.StartsWith("Hoàn thành") || title.text.StartsWith("Gợi ý");
            if (medal.gameObject.activeSelf != on) medal.gameObject.SetActive(on);
            if (on) medal.localScale = Vector3.one * (1 + 0.04f * Mathf.Sin(Time.unscaledTime * 4));
        }
    }
}
