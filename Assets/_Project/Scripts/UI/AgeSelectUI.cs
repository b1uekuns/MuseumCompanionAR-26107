using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Màn chọn độ tuổi (scene MainMenu). Gắn 3 nút trong Inspector.
    /// Chọn xong thì lưu độ tuổi và chuyển sang scene quét.
    /// </summary>
    public class AgeSelectUI : MonoBehaviour
    {
        [SerializeField] Button childButton;
        [SerializeField] Button studentButton;
        [SerializeField] Button adultButton;
        [Tooltip("Hiện độ tuổi đã chọn lần trước (có thể để trống)")]
        [SerializeField] Text currentLabel;
        [SerializeField] bool goToScanAfterSelect = true;

        void Awake()
        {
            if (childButton) childButton.onClick.AddListener(() => Select(AgeLevel.Child));
            if (studentButton) studentButton.onClick.AddListener(() => Select(AgeLevel.Student));
            if (adultButton) adultButton.onClick.AddListener(() => Select(AgeLevel.Adult));
        }

        void OnEnable() => RefreshLabel();

        void Select(AgeLevel level)
        {
            AgeModeManager.Set(level);
            RefreshLabel();
            if (goToScanAfterSelect) SceneFlow.GoToScan();
        }

        void RefreshLabel()
        {
            if (!currentLabel) return;
            currentLabel.text = AgeModeManager.HasChosen
                ? $"Lần trước bạn chọn: {AgeModeManager.DisplayName(AgeModeManager.Current)}"
                : "Bạn thuộc nhóm tuổi nào?";
        }
    }
}
