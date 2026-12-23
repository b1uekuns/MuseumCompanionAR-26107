using System.Collections;
using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Bảng thông tin hiện vật ở nửa dưới màn hình (scene ARScan).
    /// Hiện khi ExhibitEvents.Found, cập nhật khi đổi độ tuổi, ẩn sau hideDelay giây khi mất thẻ.
    /// </summary>
    public class InfoPanelUI : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Text titleText;
        [SerializeField] Text periodText;
        [SerializeField] Text bodyText;
        [SerializeField] Button changeAgeButton;
        [SerializeField] Button narrationButton;
        [SerializeField] AudioSource audioSource;
        [Tooltip("Giữ panel thêm vài giây sau khi mất thẻ để người dùng đọc tiếp")]
        [SerializeField] float hideDelay = 4f;

        ArtifactData current;
        Coroutine hideRoutine;

        void Awake()
        {
            if (changeAgeButton) changeAgeButton.onClick.AddListener(SceneFlow.GoToMainMenu);
            if (narrationButton) narrationButton.onClick.AddListener(ToggleNarration);
            if (panel) panel.SetActive(false);
        }

        void OnEnable()
        {
            ExhibitEvents.Found += Show;
            ExhibitEvents.Lost += OnLost;
            AgeModeManager.Changed += OnAgeChanged;
            ExhibitEvents.PauseChanged += OnPauseChanged;
            Screen.sleepTimeout = SleepTimeout.NeverSleep; // màn quét: không tự tắt khi đang xem mô hình, nghe thuyết minh
        }

        void OnDisable()
        {
            ExhibitEvents.Found -= Show;
            ExhibitEvents.Lost -= OnLost;
            AgeModeManager.Changed -= OnAgeChanged;
            ExhibitEvents.PauseChanged -= OnPauseChanged;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        void Show(ArtifactData a)
        {
            if (hideRoutine != null) { StopCoroutine(hideRoutine); hideRoutine = null; }
            if (current != a && audioSource) audioSource.Stop();
            current = a;
            Refresh();
            if (panel) panel.SetActive(true);
        }

        void OnLost(ArtifactData a)
        {
            if (a != current || !isActiveAndEnabled) return;
            if (hideRoutine != null) StopCoroutine(hideRoutine);
            hideRoutine = StartCoroutine(HideLater());
        }

        IEnumerator HideLater()
        {
            yield return new WaitForSeconds(hideDelay);
            if (panel) panel.SetActive(false);
            if (audioSource) audioSource.Stop();
            hideRoutine = null;
        }

        /// <summary>Trò chơi mở bảng gợi ý hoặc báo tìm sai: ẩn ngay, không chờ hideDelay.</summary>
        void OnPauseChanged()
        {
            if (!ExhibitEvents.Paused || ExhibitEvents.PauseKeep == current) return;
            if (hideRoutine != null) { StopCoroutine(hideRoutine); hideRoutine = null; }
            if (panel) panel.SetActive(false);
            if (audioSource) audioSource.Stop();
        }

        void OnAgeChanged(AgeLevel _) => Refresh();

        void Refresh()
        {
            if (current == null) return;
            var age = AgeModeManager.Current;
            if (titleText) titleText.text = current.displayName;
            if (periodText) periodText.text = current.period;
            if (bodyText)
            {
                string hint = MuseumCompanion.Interaction.ArtifactTapFx.Hint(current);
                bodyText.text = current.GetDescription(age) + (hint != null ? $"\n\n<color=#F2C94C><b>Mẹo:</b> {hint}.</color>" : "");
                bodyText.supportRichText = true;
            }
            if (narrationButton) narrationButton.interactable = current.GetNarration(age) != null;
        }

        void ToggleNarration()
        {
            if (current == null || !audioSource) return;
            if (audioSource.isPlaying) { audioSource.Stop(); return; }
            audioSource.clip = current.GetNarration(AgeModeManager.Current);
            if (audioSource.clip) audioSource.Play();
        }
    }
}
