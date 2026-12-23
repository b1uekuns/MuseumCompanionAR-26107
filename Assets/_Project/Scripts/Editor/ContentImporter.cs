using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MuseumCompanion.Core;
using UnityEditor;
using UnityEngine;

namespace MuseumCompanion.EditorTools
{
    /// <summary>
    /// Nạp nội dung từ Assets/_Project/Content/artifacts.json thành các ArtifactData asset
    /// và cập nhật Resources/ArtifactDatabase.asset.
    /// Chỉ ghi đè phần văn bản; mô hình, ảnh, âm thanh đã gán tay được giữ nguyên.
    /// </summary>
    public static class ContentImporter
    {
        public const string JsonPath = "Assets/_Project/Content/artifacts.json";
        const string AssetDir = "Assets/_Project/Data/Artifacts";
        const string DbPath = "Assets/_Project/Resources/ArtifactDatabase.asset";

        // ----- Cấu trúc JSON -----
        [Serializable] class Root { public ArtifactJson[] artifacts; }
        [Serializable] class TextJson { public string child, student, adult; }
        /// <summary>anchor: [x, y, z] tương đối theo khối bao mô hình (xem Hotspot.anchor); có anchor thì localPosition do công cụ tính.</summary>
        [Serializable] class HotspotJson { public string id, title; public Vector3 localPosition; public float[] anchor; public TextJson description; }
        [Serializable] class QuizJson { public string question; public string[] options; public int correctIndex; public string explanation; public string ages; }
        [Serializable]
        class ArtifactJson
        {
            public string id, displayName, zone, targetName, period, origin;
            public int order, yearFrom, yearTo;
            public bool isCore = true;
            public string tapAction;
            public float[] lightAnchors;   // x,y,z nối tiếp cho từng ngọn lửa
            public TextJson description, clue;
            public HotspotJson[] hotspots;
            public QuizJson[] quiz;
        }

        /// <summary>
        /// Gán file thuyết minh do nhóm thu âm: Assets/_Project/Art/Audio/&lt;id&gt;_&lt;child|student|adult&gt;.(mp3|wav|ogg).
        /// Kịch bản: Docs/KichBan_ThuyetMinh.md.
        /// </summary>
        [MenuItem("Museum/Content/Assign narration", priority = 3)]
        public static void AssignNarration()
        {
            const string dir = "Assets/_Project/Art/Audio";
            int n = 0;
            foreach (var a in ArtifactRegistry.All)
            {
                AudioClip Find(string age)
                {
                    foreach (var ext in new[] { "mp3", "wav", "ogg" })
                    {
                        var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{dir}/{a.id}_{age}.{ext}");
                        if (c) { n++; return c; }
                    }
                    return null;
                }
                a.narration.child = Find("child");
                a.narration.student = Find("student");
                a.narration.adult = Find("adult");
                EditorUtility.SetDirty(a);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[ContentImporter] Đã gán {n} file thuyết minh từ {dir}.");
        }

        [MenuItem("Museum/Content/Import artifacts.json", priority = 1)]
        public static void Import()
        {
            if (!File.Exists(JsonPath))
            {
                Debug.LogError($"Không thấy {JsonPath}");
                return;
            }
            var root = JsonUtility.FromJson<Root>(File.ReadAllText(JsonPath, Encoding.UTF8));
            Directory.CreateDirectory(AssetDir);
            Directory.CreateDirectory(Path.GetDirectoryName(DbPath));

            var db = AssetDatabase.LoadAssetAtPath<ArtifactDatabase>(DbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ArtifactDatabase>();
                AssetDatabase.CreateAsset(db, DbPath);
            }
            db.artifacts.Clear();

            foreach (var j in root.artifacts)
            {
                string path = $"{AssetDir}/{j.id}.asset";
                var a = AssetDatabase.LoadAssetAtPath<ArtifactData>(path);
                if (a == null)
                {
                    a = ScriptableObject.CreateInstance<ArtifactData>();
                    AssetDatabase.CreateAsset(a, path);
                }
                Apply(j, a);
                EditorUtility.SetDirty(a);
                db.artifacts.Add(a);
            }
            db.artifacts.Sort((x, y) => x.order.CompareTo(y.order));
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ContentImporter] Đã nạp {root.artifacts.Length} hiện vật vào {DbPath}");
            Validate();
        }

        static void Apply(ArtifactJson j, ArtifactData a)
        {
            a.id = j.id;
            a.displayName = j.displayName;
            a.zone = Enum.TryParse(j.zone, true, out MuseumZone z) ? z : MuseumZone.DongSon;
            a.order = j.order;
            a.isCore = j.isCore;
            a.targetName = j.targetName;
            a.period = j.period;
            a.origin = j.origin;
            a.description = ToText(j.description);
            a.clue = ToText(j.clue);
            a.yearFrom = j.yearFrom;
            a.yearTo = j.yearTo != 0 ? j.yearTo : j.yearFrom;
            a.tapAction = j.tapAction ?? "";
            a.lightAnchors = new List<Vector3>();
            if (j.lightAnchors != null)
                for (int i = 0; i + 2 < j.lightAnchors.Length; i += 3)
                    a.lightAnchors.Add(new Vector3(j.lightAnchors[i], j.lightAnchors[i + 1], j.lightAnchors[i + 2]));

            // Giữ vị trí hotspot đã chỉnh tay trong Inspector nếu id trùng (trừ hotspot có anchor: vị trí do công cụ tính).
            var oldPos = new Dictionary<string, Vector3>();
            foreach (var h in a.hotspots) if (!string.IsNullOrEmpty(h.id)) oldPos[h.id] = h.localPosition;
            a.hotspots = new List<Hotspot>();
            foreach (var h in j.hotspots ?? Array.Empty<HotspotJson>())
            {
                bool anch = h.anchor != null && h.anchor.Length == 3;
                a.hotspots.Add(new Hotspot
                {
                    id = h.id,
                    title = h.title,
                    localPosition = oldPos.TryGetValue(h.id ?? "", out var p) ? p : h.localPosition,
                    anchor = anch ? new Vector3(h.anchor[0], h.anchor[1], h.anchor[2]) : new Vector3(float.NaN, float.NaN, float.NaN),
                    description = ToText(h.description),
                });
            }

            a.quiz = new List<QuizQuestion>();
            foreach (var q in j.quiz ?? Array.Empty<QuizJson>())
                a.quiz.Add(new QuizQuestion
                {
                    question = q.question,
                    options = q.options,
                    correctIndex = q.correctIndex,
                    explanation = q.explanation,
                    ages = ParseAges(q.ages),
                });
        }

        static AgeText ToText(TextJson t) =>
            t == null ? new AgeText() : new AgeText { child = t.child, student = t.student, adult = t.adult };

        /// <summary>"All" hoặc tổ hợp "Child,Student", "Student,Adult"...</summary>
        static AgeMask ParseAges(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return AgeMask.All;
            AgeMask m = AgeMask.None;
            foreach (var part in s.Split(',', '|'))
                if (Enum.TryParse(part.Trim(), true, out AgeMask v)) m |= v;
            return m == AgeMask.None ? AgeMask.All : m;
        }

        [MenuItem("Museum/Content/Validate content", priority = 2)]
        public static bool Validate()
        {
            var db = AssetDatabase.LoadAssetAtPath<ArtifactDatabase>(DbPath);
            if (db == null) { Debug.LogError("Chưa có ArtifactDatabase. Chạy Import trước."); return false; }

            int errors = 0, todos = 0;
            var ids = new HashSet<string>();
            var targets = new HashSet<string>();
            foreach (var a in db.artifacts)
            {
                void Err(string m) { errors++; Debug.LogError($"[{a.id}] {m}", a); }
                void Todo(string m) { todos++; Debug.LogWarning($"[{a.id}] {m}", a); }

                if (!ids.Add(a.id)) Err("Trùng id");
                if (string.IsNullOrEmpty(a.targetName)) Err("Thiếu targetName");
                else if (!targets.Add(a.targetName)) Err("Trùng targetName");
                foreach (AgeLevel lv in Enum.GetValues(typeof(AgeLevel)))
                {
                    string d = a.GetDescription(lv);
                    if (string.IsNullOrWhiteSpace(d) || d.Contains("TODO")) Todo($"Nội dung {lv} chưa viết");
                    if (a.GetQuiz(lv).Count == 0) Todo($"Chưa có câu hỏi quiz cho {lv}");
                }
                foreach (var q in a.quiz)
                    if (q.options == null || q.correctIndex < 0 || q.correctIndex >= q.options.Length)
                        Err($"Câu hỏi '{q.question}' có correctIndex sai");
                if (a.modelPrefab == null) Todo("Chưa gán modelPrefab");
            }
            Debug.Log($"[ContentImporter] Kiểm tra xong: {db.artifacts.Count} hiện vật, {errors} lỗi, {todos} mục còn thiếu (TODO).");
            return errors == 0;
        }
    }
}
