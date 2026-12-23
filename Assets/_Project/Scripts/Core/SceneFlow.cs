using UnityEngine.SceneManagement;

namespace MuseumCompanion.Core
{
    /// <summary>Tên scene và hàm chuyển scene dùng chung, tránh gõ tên scene rải rác.</summary>
    public static class SceneFlow
    {
        public const string MainMenu = "MainMenu";     // chọn độ tuổi (Nam)
        public const string ARScan = "ARScan";         // quét thẻ AR (Thảo), trò chơi truy tìm (Nam)
        public const string Collection = "Collection"; // bộ sưu tập, huy hiệu (Nam)

        public static void GoToMainMenu() => SceneManager.LoadScene(MainMenu);
        public static void GoToScan() => SceneManager.LoadScene(ARScan);
        public static void GoToCollection() => SceneManager.LoadScene(Collection);
    }
}
