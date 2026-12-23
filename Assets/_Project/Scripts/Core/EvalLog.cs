using System;
using System.IO;
using UnityEngine;

namespace MuseumCompanion.Core
{
    /// <summary>
    /// Nhật ký buổi đánh giá (tuần 6): mỗi sự kiện một dòng CSV trong
    /// Application.persistentDataPath/eval_log.csv (trên Android:
    /// /sdcard/Android/data/com.nhom26107.museumcompanion/files/eval_log.csv).
    /// Cột: session,time,event,artifact,detail. "session" = thời điểm bắt đầu tiến độ hiện tại,
    /// nên mỗi lần bấm "Xóa tiến độ" cho người thử mới là một phiên mới.
    /// Lấy file về máy tính: adb pull /sdcard/Android/data/com.nhom26107.museumcompanion/files/eval_log.csv
    /// </summary>
    public static class EvalLog
    {
        public const string FileName = "eval_log.csv";
        const string Header = "session,time,event,artifact,detail";

        /// <summary>Tắt ghi (dùng trong test nếu cần).</summary>
        public static bool Enabled = true;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Write(string evt, string artifactId = "", string detail = "")
        {
            if (!Enabled) return;
            try
            {
                bool fresh = !File.Exists(FilePath);
                string line = string.Join(",", Csv(ProgressManager.Data.startedAt), Csv(DateTime.Now.ToString("s")),
                                          Csv(evt), Csv(artifactId), Csv(detail));
                File.AppendAllText(FilePath, (fresh ? Header + "\n" : "") + line + "\n");
            }
            catch (Exception e) { Debug.LogWarning($"[EvalLog] {e.Message}"); }
        }

        static string Csv(string s)
        {
            s ??= "";
            return s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }
    }
}
