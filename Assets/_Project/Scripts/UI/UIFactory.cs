using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>Tạo nhanh phần tử giao diện lúc chạy (legacy UI), dùng chung bảng màu của app.</summary>
    public static class UIFactory
    {
        public static readonly Color Bg = new Color32(0x2B, 0x1E, 0x16, 0xF0);     // nâu đồng đậm
        public static readonly Color Accent = new Color32(0xF2, 0xC9, 0x4C, 0xFF); // vàng
        public static readonly Color ButtonColor = new Color32(0x8C, 0x5A, 0x2B, 0xFF);
        public static readonly Color Locked = new Color32(0x55, 0x4C, 0x45, 0xFF);
        public static readonly Color Correct = new Color32(0x3E, 0x8E, 0x4F, 0xFF);
        public static readonly Color Wrong = new Color32(0xB0, 0x3A, 0x2E, 0xFF);

        static Font _font;
        public static Font Font => _font ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortingOrder;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1080, 1920);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Đặt theo anchor tỉ lệ (0..1) trong cha.</summary>
        public static RectTransform Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Panel(string name, Transform parent, Color color)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color,
                                 FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.text = text; t.font = Font; t.fontSize = size; t.color = color; t.fontStyle = style;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(string name, Transform parent, string label, int size = 44)
        {
            var img = Panel(name, parent, ButtonColor);
            var b = img.gameObject.AddComponent<Button>();
            var t = Label("Label", img.transform, label, size, Color.white, FontStyle.Bold);
            Place(t.rectTransform, 0.03f, 0f, 0.97f, 1f);
            return b;
        }

        public static void SetLabel(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t) t.text = text;
        }

        /// <summary>Danh sách cuộn dọc; trả về RectTransform chứa các dòng.</summary>
        public static RectTransform ScrollList(string name, Transform parent, float spacing = 20)
        {
            var root = Rect(name, parent);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            root.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            root.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", root);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content;
            sr.horizontal = false;
            sr.viewport = root;
            return content;
        }
    }
}
