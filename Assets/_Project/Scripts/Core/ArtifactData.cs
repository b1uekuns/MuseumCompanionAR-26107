using System;
using System.Collections.Generic;
using UnityEngine;

namespace MuseumCompanion.Core
{
    /// <summary>Độ tuổi người dùng. Giá trị int dùng làm chỉ số mảng.</summary>
    public enum AgeLevel { Child = 0, Student = 1, Adult = 2 }

    /// <summary>Tập độ tuổi áp dụng cho một câu hỏi quiz.</summary>
    [Flags]
    public enum AgeMask { None = 0, Child = 1, Student = 2, Adult = 4, All = Child | Student | Adult }

    /// <summary>Khu trưng bày. Sculpture (Khu C · Điêu khắc Lý–Trần) thêm cùng mô hình của Đức.</summary>
    public enum MuseumZone { DongSon = 0, Ceramics = 1, Sculpture = 2 }

    /// <summary>Một nội dung văn bản có 3 phiên bản theo độ tuổi.</summary>
    [Serializable]
    public class AgeText
    {
        [TextArea(2, 10)] public string child;
        [TextArea(2, 10)] public string student;
        [TextArea(2, 10)] public string adult;

        public string Get(AgeLevel level)
        {
            string s = level switch
            {
                AgeLevel.Child => child,
                AgeLevel.Student => student,
                _ => adult,
            };
            // Nếu thiếu bản cho độ tuổi này thì lấy bản gần nhất.
            if (string.IsNullOrWhiteSpace(s)) s = !string.IsNullOrWhiteSpace(student) ? student : (adult ?? child);
            return s ?? string.Empty;
        }
    }

    /// <summary>File thuyết minh theo độ tuổi.</summary>
    [Serializable]
    public class AgeAudio
    {
        public AudioClip child;
        public AudioClip student;
        public AudioClip adult;

        public AudioClip Get(AgeLevel level) => level switch
        {
            AgeLevel.Child => child ? child : student,
            AgeLevel.Student => student ? student : adult,
            _ => adult ? adult : student,
        };
    }

    /// <summary>Điểm chạm trên mô hình 3D (vị trí local so với gốc mô hình).</summary>
    [Serializable]
    public class Hotspot
    {
        public string id;
        public string title;
        public Vector3 localPosition;
        public AgeText description = new AgeText();
        [Tooltip("Vị trí tương đối theo khối bao mô hình (x, z: -1..1 theo nửa bề rộng, -z là mặt trước; y: 0..1 theo chiều cao). " +
                 "Menu Museum > Art > Setup real models bắn tia lên bề mặt để ra localPosition. NaN = không dùng.")]
        public Vector3 anchor = new Vector3(float.NaN, float.NaN, float.NaN);
        public bool HasAnchor => !float.IsNaN(anchor.x);
    }

    [Serializable]
    public class QuizQuestion
    {
        [TextArea(1, 4)] public string question;
        public string[] options = new string[4];
        public int correctIndex;
        [TextArea(1, 4)] public string explanation;
        public AgeMask ages = AgeMask.All;

        public bool AppliesTo(AgeLevel level) => (ages & (AgeMask)(1 << (int)level)) != 0;
        public bool IsCorrect(int optionIndex) => optionIndex == correctIndex;
    }

    /// <summary>
    /// Dữ liệu của một hiện vật, dùng cho mọi phần của app (quét, quiz, trò chơi truy tìm, bộ sưu tập).
    /// Phần văn bản được nạp từ Content/artifacts.json (menu Museum > Content > Import);
    /// mô hình, ảnh, âm thanh gán tay trong Inspector và không bị ghi đè khi import lại.
    /// </summary>
    [CreateAssetMenu(fileName = "Artifact", menuName = "Museum/Artifact Data")]
    public class ArtifactData : ScriptableObject
    {
        [Header("Định danh")]
        public string id;
        public string displayName;
        public MuseumZone zone;
        [Tooltip("Thứ tự trong trò chơi truy tìm (1, 2, 3...)")]
        public int order;
        [Tooltip("Hiện vật bắt buộc (true) hay làm thêm (false)")]
        public bool isCore = true;

        [Header("Liên kết AR")]
        [Tooltip("Phải trùng CHÍNH XÁC tên Image Target trong Vuforia database")]
        public string targetName;

        [Header("Thông tin")]
        public string period;
        [TextArea(1, 4)] public string origin;
        public AgeText description = new AgeText();
        [Tooltip("Gợi ý để người chơi tìm hiện vật này trong trò chơi truy tìm")]
        public AgeText clue = new AgeText();

        [Header("Tài nguyên (gán tay)")]
        public GameObject modelPrefab;
        public Sprite thumbnail;
        public AgeAudio narration = new AgeAudio();

        [Header("Dòng thời gian (năm, âm = trước Công nguyên)")]
        public int yearFrom;
        public int yearTo;

        [Header("Tương tác")]
        [Tooltip("Chạm vào mô hình: drum (tiếng trống), bell (tiếng chuông), lamp (thắp đèn); để trống = không có")]
        public string tapAction;
        [Tooltip("Vị trí tương đối các ngọn lửa khi thắp đèn, cùng quy ước với Hotspot.anchor")]
        public List<Vector3> lightAnchors = new List<Vector3>();
        [Tooltip("Vị trí ngọn lửa trong prefab (m), tính từ lightAnchors")]
        public List<Vector3> lightPoints = new List<Vector3>();
        public List<Hotspot> hotspots = new List<Hotspot>();
        public List<QuizQuestion> quiz = new List<QuizQuestion>();

        public string GetDescription(AgeLevel level) => description.Get(level);
        public string GetClue(AgeLevel level) => clue.Get(level);
        public AudioClip GetNarration(AgeLevel level) => narration.Get(level);

        public List<QuizQuestion> GetQuiz(AgeLevel level)
        {
            var list = new List<QuizQuestion>();
            foreach (var q in quiz) if (q.AppliesTo(level)) list.Add(q);
            return list;
        }
    }
}
