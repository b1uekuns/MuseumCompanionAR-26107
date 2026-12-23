using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Hiện FPS trung bình (cập nhật mỗi 0,5 s) ở góc màn hình quét để đo hiệu năng trên điện thoại (tuần 5).
    /// Chạm 3 lần liên tiếp vào số FPS để ẩn/hiện; trạng thái lưu trong PlayerPrefs.
    /// </summary>
    public class FpsCounter : MonoBehaviour
    {
        const string Pref = "mc.showFps";
        Text label;
        Button button;
        int frames, taps;
        bool visible;
        float elapsed, lastTap, logAt = 5f, logSum; int logN;

        void Awake()
        {
            Application.targetFrameRate = 60;
            var bg = UIFactory.Panel("Fps", transform, new Color(0, 0, 0, 0.45f));
            UIFactory.Place(bg.rectTransform, 0.03f, 0.765f, 0.25f, 0.81f);
            button = bg.gameObject.AddComponent<Button>();
            button.onClick.AddListener(OnTap);
            label = UIFactory.Label("Text", bg.transform, "-- FPS", 32, Color.white, FontStyle.Bold);
            UIFactory.Place(label.rectTransform, 0, 0, 1, 1);
            SetVisible(PlayerPrefs.GetInt(Pref, 0) == 1); // mặc định ẩn (bản đánh giá tuần 6); chạm 3 lần để hiện
        }

        void Update()
        {
            frames++;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < 0.5f) return;
            float fps = frames / elapsed;
            label.text = $"{fps:0} FPS";
            logSum += fps; logN++;
            if (Time.unscaledTime >= logAt) // ghi FPS trung bình 5 s vào nhật ký (đo hiệu năng không cần đọc màn hình)
            {
                Core.EvalLog.Write("fps", Core.ExhibitEvents.Current?.id, (logSum / logN).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                logAt = Time.unscaledTime + 5f; logSum = 0; logN = 0;
            }
            var c = fps >= 25 ? Color.white : new Color(1f, 0.6f, 0.5f);
            c.a = visible ? 1f : 0f;
            label.color = c;
            frames = 0; elapsed = 0;
        }

        void OnTap()
        {
            taps = Time.unscaledTime - lastTap < 0.5f ? taps + 1 : 1;
            lastTap = Time.unscaledTime;
            if (taps < 3) return;
            taps = 0;
            bool show = !visible;
            SetVisible(show);
            PlayerPrefs.SetInt(Pref, show ? 1 : 0);
        }

        void SetVisible(bool on)
        {
            visible = on;
            var c = label.color; c.a = on ? 1f : 0f; label.color = c;
            button.image.color = new Color(0, 0, 0, on ? 0.45f : 0.01f);
        }
    }
}
