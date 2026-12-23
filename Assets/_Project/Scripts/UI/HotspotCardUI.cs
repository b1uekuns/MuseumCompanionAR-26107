using System.Collections;
using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Thẻ nhỏ hiện thông tin điểm chạm (tên + nội dung theo độ tuổi) ngay trên bảng thông tin.
    /// Tự ẩn sau vài giây, khi chạm vào thẻ, hoặc khi mất hiện vật. Tự dựng giao diện trong canvas cha.
    /// </summary>
    public class HotspotCardUI : MonoBehaviour
    {
        [SerializeField] float showSeconds = 8f;

        GameObject card;
        Text title, body;
        ArtifactData artifact;
        Hotspot hotspot;
        Coroutine hideRoutine;

        void Awake()
        {
            var img = UIFactory.Panel("HotspotCard", transform, new Color32(0x14, 0x0E, 0x0A, 0xF0));
            UIFactory.Place(img.rectTransform, 0.04f, 0.435f, 0.96f, 0.6f);
            img.gameObject.AddComponent<Button>().onClick.AddListener(Hide);
            title = UIFactory.Label("Title", img.transform, "", 44, UIFactory.Accent, FontStyle.Bold, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, 0.04f, 0.68f, 0.96f, 0.96f);
            body = UIFactory.Label("Body", img.transform, "", 36, Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
            UIFactory.Place(body.rectTransform, 0.04f, 0.06f, 0.96f, 0.66f);
            card = img.gameObject;
            card.SetActive(false);
        }

        void OnEnable()
        {
            ExhibitEvents.HotspotSelected += Show;
            ExhibitEvents.Lost += OnLost;
            ExhibitEvents.Found += OnFound;
            AgeModeManager.Changed += OnAge;
        }

        void OnDisable()
        {
            ExhibitEvents.HotspotSelected -= Show;
            ExhibitEvents.Lost -= OnLost;
            ExhibitEvents.Found -= OnFound;
            AgeModeManager.Changed -= OnAge;
        }

        void Show(ArtifactData a, Hotspot h)
        {
            artifact = a; hotspot = h;
            Refresh();
            card.SetActive(true);
            card.transform.SetAsLastSibling();
            if (hideRoutine != null) StopCoroutine(hideRoutine);
            hideRoutine = StartCoroutine(HideLater());
        }

        void Refresh()
        {
            if (hotspot == null) return;
            title.text = "• " + hotspot.title;
            body.text = hotspot.description.Get(AgeModeManager.Current);
        }

        void OnAge(AgeLevel _) => Refresh();
        void OnLost(ArtifactData a) { if (a == artifact) Hide(); }
        void OnFound(ArtifactData a) { if (a != artifact) Hide(); }

        IEnumerator HideLater()
        {
            yield return new WaitForSeconds(showSeconds);
            Hide();
        }

        void Hide()
        {
            if (hideRoutine != null) { StopCoroutine(hideRoutine); hideRoutine = null; }
            if (card) card.SetActive(false);
        }
    }
}
