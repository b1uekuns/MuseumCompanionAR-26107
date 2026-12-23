using System;
using UnityEngine;

namespace MuseumCompanion.Core
{
    /// <summary>
    /// Quản lý độ tuổi đang chọn. Lưu bằng PlayerPrefs nên mở lại app vẫn giữ.
    /// Script giao diện đăng ký AgeModeManager.Changed để cập nhật nội dung khi đổi tuổi.
    /// </summary>
    public static class AgeModeManager
    {
        const string PrefKey = "museum.ageLevel";

        static AgeLevel? _current;

        /// <summary>Phát ra khi độ tuổi thay đổi.</summary>
        public static event Action<AgeLevel> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
            Changed = null;
        }

        /// <summary>Người dùng đã từng chọn độ tuổi chưa.</summary>
        public static bool HasChosen => PlayerPrefs.HasKey(PrefKey);

        public static AgeLevel Current
        {
            get
            {
                if (_current == null)
                {
                    int v = PlayerPrefs.GetInt(PrefKey, (int)AgeLevel.Student);
                    _current = Enum.IsDefined(typeof(AgeLevel), v) ? (AgeLevel)v : AgeLevel.Student;
                }
                return _current.Value;
            }
        }

        public static void Set(AgeLevel level)
        {
            bool changed = _current != level;
            _current = level;
            PlayerPrefs.SetInt(PrefKey, (int)level);
            PlayerPrefs.Save();
            if (changed) Changed?.Invoke(level);
        }

        /// <summary>Tên hiển thị tiếng Việt của độ tuổi.</summary>
        public static string DisplayName(AgeLevel level) => level switch
        {
            AgeLevel.Child => "Thiếu nhi (6–11 tuổi)",
            AgeLevel.Student => "Học sinh (12–17 tuổi)",
            _ => "Người lớn",
        };
    }
}
