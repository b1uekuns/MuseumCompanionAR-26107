using MuseumCompanion.Core;
using UnityEngine;

namespace MuseumCompanion.Game
{
    /// <summary>
    /// Chế độ tham quan tự do: quét được hiện vật nào thì ghi "đã khám phá" vào tiến độ
    /// để màn Bộ sưu tập hiển thị. (Trò chơi truy tìm mở khóa theo luật riêng, xem HuntUI.)
    /// </summary>
    public class DiscoveryRecorder : MonoBehaviour
    {
        void OnEnable() => ExhibitEvents.Found += OnFound;
        void OnDisable() => ExhibitEvents.Found -= OnFound;

        /// <summary>Đang chơi truy tìm thì hiện vật chỉ mở khóa khi quét đúng theo gợi ý (HuntUI bật cờ này).</summary>
        public static bool Suspended;

        void OnFound(ArtifactData a)
        {
            if (Suspended) return;
            if (ProgressManager.Unlock(a)) Debug.Log($"[Discovery] Mở khóa {a.id} ({ProgressManager.UnlockedCount})");
        }
    }
}
