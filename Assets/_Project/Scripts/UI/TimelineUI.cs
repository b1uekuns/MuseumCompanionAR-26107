using System.Collections.Generic;
using System.Linq;
using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Màn Dòng thời gian (mở từ Bộ sưu tập): xếp các hiện vật theo thời kỳ, từ Đông Sơn – Sa Huỳnh đến Lê – Nguyễn.
    /// Hiện vật đã khám phá hiện ảnh và tên; chưa khám phá hiện bóng mờ và "???" để gợi tò mò.
    /// Giúp người học nắm niên đại tương đối (mục tiêu học tập MT2).
    /// </summary>
    public class TimelineUI : MonoBehaviour
    {
        /// <summary>Thời kỳ: tên, khoảng thời gian hiển thị, năm bắt đầu (hiện vật có yearFrom &lt; năm của thời kỳ sau thì thuộc thời kỳ này).</summary>
        public static readonly (string name, string range, int from)[] Eras =
        {
            ("Đông Sơn – Sa Huỳnh", "Khoảng 2.500 – 2.000 năm trước", int.MinValue),
            ("Thời Lý – Trần", "1009 – 1400", 600),
            ("Thời Lê sơ – Mạc", "Thế kỷ XV – XVI", 1400),
            ("Thời Lê trung hưng – Nguyễn", "Thế kỷ XVII – XIX", 1500),
        };

        public static int EraOf(ArtifactData a)
        {
            int e = 0;
            for (int i = 1; i < Eras.Length; i++) if (a.yearFrom >= Eras[i].from) e = i;
            return e;
        }

        /// <summary>Năm dạng chữ: 300–100 TCN, năm 1264, 1226–1400...</summary>
        public static string FormatYears(int a, int b)
        {
            string Y(int y) => y < 0 ? $"{-y} TCN" : (y == 0 ? "đầu Công nguyên" : y.ToString());
            if (a == b) return a < 0 ? $"khoảng {-a} TCN" : $"năm {a}";
            if (a < 0 && b < 0) return $"{-a}–{-b} TCN";
            return $"{Y(a)} – {Y(b)}";
        }

        static GameObject current;

        public static void Open(Transform parent)
        {
            if (current) Destroy(current);
            var bg = UIFactory.Panel("Timeline", parent, new Color32(0x1E, 0x15, 0x0F, 0xFF));
            UIFactory.Place(bg.rectTransform, 0, 0, 1, 1);
            current = bg.gameObject;
            bg.gameObject.AddComponent<TimelineUI>();

            var title = UIFactory.Label("Title", bg.transform, "DÒNG THỜI GIAN", 60, UIFactory.Accent, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, 0.05f, 0.92f, 0.95f, 0.98f);
            int found = ArtifactRegistry.All.Count(a => ProgressManager.IsUnlocked(a.id));
            var sub = UIFactory.Label("Sub", bg.transform,
                $"Đã khám phá {found}/{ArtifactRegistry.All.Count} hiện vật · Hiện vật mờ là chưa tìm thấy", 30, Color.white);
            UIFactory.Place(sub.rectTransform, 0.05f, 0.87f, 0.95f, 0.92f);

            var list = UIFactory.ScrollList("List", bg.transform, 10);
            UIFactory.Place((RectTransform)list.parent, 0.03f, 0.13f, 0.97f, 0.86f);

            var groups = ArtifactRegistry.All.GroupBy(EraOf).ToDictionary(g => g.Key, g => g.OrderBy(a => a.yearFrom).ToList());
            for (int i = 0; i < Eras.Length; i++)
                AddEra(list, Eras[i].name, Eras[i].range, groups.TryGetValue(i, out var l) ? l : new List<ArtifactData>(), i == Eras.Length - 1);

            var close = UIFactory.Button("Close", bg.transform, "Đóng", 44);
            UIFactory.Place((RectTransform)close.transform, 0.3f, 0.03f, 0.7f, 0.10f);
            close.onClick.AddListener(() => Destroy(bg.gameObject));
        }

        static void AddEra(RectTransform list, string name, string range, List<ArtifactData> items, bool last)
        {
            const int cols = 3;
            int rows = Mathf.Max(1, (items.Count + cols - 1) / cols);
            float h = 130 + rows * 330;
            var block = UIFactory.Rect($"Era_{name}", list);
            block.gameObject.AddComponent<LayoutElement>().preferredHeight = h;

            // trục thời gian bên trái: đường dọc + chấm tròn
            var line = UIFactory.Panel("Line", block, new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.6f));
            line.raycastTarget = false;
            var lr = line.rectTransform;
            lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(0, 1);
            lr.offsetMin = new Vector2(36, last ? h - 130 : -10); lr.offsetMax = new Vector2(44, -50);   // nối sang thời kỳ sau
            var dot = UIFactory.Panel("Dot", block, UiTheme.Gold);
            dot.sprite = UiTheme.Circle; dot.raycastTarget = false;
            var dr = dot.rectTransform; dr.anchorMin = dr.anchorMax = new Vector2(0, 1); dr.pivot = new Vector2(0.5f, 0.5f);
            dr.sizeDelta = new Vector2(44, 44); dr.anchoredPosition = new Vector2(40, -50);

            var t = UIFactory.Label("Era", block, $"<b>{name}</b>  <size=28>{range}</size>", 40, UIFactory.Accent, FontStyle.Normal, TextAnchor.MiddleLeft);
            t.supportRichText = true;
            var tr = t.rectTransform; tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0, 1);
            tr.offsetMin = new Vector2(90, -100); tr.offsetMax = new Vector2(-10, -10);

            var grid = UIFactory.Rect("Grid", block);
            grid.anchorMin = new Vector2(0, 0); grid.anchorMax = new Vector2(1, 1);
            grid.offsetMin = new Vector2(90, 10); grid.offsetMax = new Vector2(-10, -115);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(285, 315); gl.spacing = new Vector2(14, 14);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = cols;
            // ô co theo chiều rộng thật của màn hình (máy hẹp không bị cắt cột bên phải)
            var fit = grid.gameObject.AddComponent<FitGrid>();
            fit.cols = cols; fit.rows = rows; fit.block = block.GetComponent<LayoutElement>();
            if (items.Count == 0)
            {
                var none = UIFactory.Label("None", grid, "(chưa có hiện vật)", 30, new Color(1, 1, 1, 0.5f), FontStyle.Italic);
                return;
            }
            foreach (var a in items) AddTile(grid, a);
        }

        /// <summary>Tính lại kích thước ô lưới theo chiều rộng thật, giữ tỉ lệ ô 285 × 315, và chiều cao khối thời kỳ.</summary>
        class FitGrid : MonoBehaviour
        {
            public int cols, rows; public LayoutElement block;
            float lastW = -1;
            void LateUpdate()
            {
                var rt = (RectTransform)transform;
                float w = rt.rect.width;
                if (w <= 0 || Mathf.Abs(w - lastW) < 0.5f) return;
                lastW = w;
                var gl = GetComponent<GridLayoutGroup>();
                float cw = Mathf.Floor((w - gl.spacing.x * (cols - 1)) / cols);
                float ch = Mathf.Round(cw * 315f / 285f);
                gl.cellSize = new Vector2(cw, ch);
                if (block) block.preferredHeight = 125 + rows * (ch + gl.spacing.y);
            }
        }

        static void AddTile(RectTransform grid, ArtifactData a)
        {
            bool found = ProgressManager.IsUnlocked(a.id);
            var cell = UIFactory.Panel($"Tile_{a.id}", grid, found ? new Color32(0x4A, 0x33, 0x22, 0xFF) : new Color32(0x33, 0x2A, 0x24, 0xFF));
            if (a.thumbnail)
            {
                var img = UIFactory.Panel("Thumb", cell.transform, found ? Color.white : new Color(0, 0, 0, 0.55f));
                img.sprite = a.thumbnail; img.preserveAspect = true; img.raycastTarget = false;
                UIFactory.Place(img.rectTransform, 0.06f, 0.30f, 0.94f, 0.97f);
            }
            var label = UIFactory.Label("Name", cell.transform, "", 26, Color.white);
            label.supportRichText = true;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 14; label.resizeTextMaxSize = 26;
            label.text = found ? $"<b>{a.displayName}</b>\n<size=22>{FormatYears(a.yearFrom, a.yearTo)}</size>"
                               : $"<b>???</b>\n<size=22>{FormatYears(a.yearFrom, a.yearTo)}</size>";
            UIFactory.Place(label.rectTransform, 0.04f, 0.02f, 0.96f, 0.30f);
        }
    }
}
