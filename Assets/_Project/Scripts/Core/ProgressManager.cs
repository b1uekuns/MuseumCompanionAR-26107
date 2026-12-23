using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MuseumCompanion.Core
{
    [Serializable]
    public class QuizResult
    {
        public string artifactId;
        public int correct;
        public int total;
        public string time;
    }

    [Serializable]
    public class ProgressData
    {
        public List<string> unlockedArtifacts = new List<string>();
        public List<string> badges = new List<string>();
        public List<QuizResult> quizResults = new List<QuizResult>();
        /// <summary>Chỉ số bước hiện tại của trò chơi truy tìm (0 = hiện vật đầu tiên).</summary>
        public int huntStep;
        public bool huntCompleted;
        public string startedAt;
        public string completedAt;
    }

    /// <summary>
    /// Lưu tiến độ người dùng (hiện vật đã mở khóa, huy hiệu, kết quả quiz, bước truy tìm)
    /// vào file JSON trong Application.persistentDataPath.
    /// Logic trò chơi truy tìm (Nam) gọi các hàm ở đây thay vì tự lưu.
    /// </summary>
    public static class ProgressManager
    {
        const string FileName = "progress.json";

        static ProgressData _data;

        public static event Action<ArtifactData> ArtifactUnlocked;
        public static event Action<string> BadgeAwarded;
        public static event Action<QuizResult> QuizRecorded;
        public static event Action ProgressReset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _data = null;
            ArtifactUnlocked = null; BadgeAwarded = null; QuizRecorded = null; ProgressReset = null;
        }

        static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static ProgressData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            try
            {
                _data = File.Exists(FilePath)
                    ? JsonUtility.FromJson<ProgressData>(File.ReadAllText(FilePath))
                    : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ProgressManager] Không đọc được file tiến độ, tạo mới. {e.Message}");
                _data = null;
            }
            _data ??= new ProgressData { startedAt = DateTime.Now.ToString("s") };
        }

        public static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogError($"[ProgressManager] Lỗi lưu tiến độ: {e.Message}"); }
        }

        // ---------- Hiện vật ----------
        public static bool IsUnlocked(string artifactId) => Data.unlockedArtifacts.Contains(artifactId);

        /// <summary>Mở khóa hiện vật. Trả về true nếu đây là lần đầu.</summary>
        public static bool Unlock(ArtifactData artifact)
        {
            if (artifact == null || IsUnlocked(artifact.id)) return false;
            Data.unlockedArtifacts.Add(artifact.id);
            Save();
            ArtifactUnlocked?.Invoke(artifact);
            return true;
        }

        public static int UnlockedCount => Data.unlockedArtifacts.Count;

        // ---------- Huy hiệu ----------
        public static bool HasBadge(string badgeId) => Data.badges.Contains(badgeId);

        public static bool AwardBadge(string badgeId)
        {
            if (string.IsNullOrEmpty(badgeId) || HasBadge(badgeId)) return false;
            Data.badges.Add(badgeId);
            Save();
            EvalLog.Write("badge", "", badgeId);
            BadgeAwarded?.Invoke(badgeId);
            return true;
        }

        // ---------- Quiz ----------
        public static QuizResult RecordQuiz(string artifactId, int correct, int total)
        {
            var r = new QuizResult { artifactId = artifactId, correct = correct, total = total, time = DateTime.Now.ToString("s") };
            Data.quizResults.Add(r);
            Save();
            EvalLog.Write("quiz", artifactId, $"{correct}/{total}");
            QuizRecorded?.Invoke(r);
            return r;
        }

        /// <summary>
        /// Kết quả quiz tốt nhất của một hiện vật (null nếu chưa làm). So theo tỉ lệ đúng vì số câu khác nhau theo độ tuổi
        /// (3/3 của thiếu nhi tốt hơn 3/4 của học sinh); cùng tỉ lệ thì lấy lần nhiều câu hơn.
        /// </summary>
        public static QuizResult BestQuiz(string artifactId)
        {
            QuizResult best = null;
            foreach (var r in Data.quizResults)
                if (r.artifactId == artifactId && (best == null || Better(r, best))) best = r;
            return best;
        }

        static bool Better(QuizResult a, QuizResult b)
        {
            int d = a.correct * b.total - b.correct * a.total;
            return d > 0 || (d == 0 && a.correct > b.correct);
        }

        // ---------- Trò chơi truy tìm ----------
        public static int HuntStep
        {
            get => Data.huntStep;
            set { Data.huntStep = Mathf.Max(0, value); Save(); }
        }

        public static bool HuntCompleted => Data.huntCompleted;

        public static void CompleteHunt()
        {
            if (Data.huntCompleted) return;
            Data.huntCompleted = true;
            Data.completedAt = DateTime.Now.ToString("s");
            Save();
            EvalLog.Write("hunt_completed");
        }

        /// <summary>Xóa toàn bộ tiến độ (dùng khi đổi người thử trong buổi đánh giá).</summary>
        public static void ResetAll()
        {
            _data = new ProgressData { startedAt = DateTime.Now.ToString("s") };
            Save();
            EvalLog.Write("reset");
            ProgressReset?.Invoke();
        }
    }
}
