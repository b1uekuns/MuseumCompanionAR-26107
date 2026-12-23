using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Âm thanh và hiệu ứng phản hồi (không rung máy). Âm thanh được tổng hợp bằng code (không dùng file ngoài):
    /// đúng = "ting" hai nốt, sai = tiếng trầm nhẹ, nhận huy hiệu = đoạn nhạc 4 nốt + pháo giấy, mô hình xuất hiện = chuông nhỏ.
    /// </summary>
    public static class Fx
    {
        static AudioSource src;
        static AudioClip _ok, _wrong, _badge, _found;
        static float lastFound = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Fx");
            Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            ProgressManager.BadgeAwarded += _ => Badge();
            ExhibitEvents.Found += _ => { if (Time.unscaledTime - lastFound > 2f) Play(Found, 0.5f); lastFound = Time.unscaledTime; };
        }

        public static void Correct() => Play(Ok, 0.8f);
        public static void Wrong() => Play(WrongClip, 0.7f);

        public static void Badge()
        {
            Play(BadgeClip, 0.8f);
            Confetti.Burst();
        }

        static void Play(AudioClip c, float vol) { if (src && c) src.PlayOneShot(c, vol); }

        // ---- tương tác chạm vào mô hình (tuần 7) ----
        static AudioClip _drum, _bell, _ignite;
        public static void Drum() => Play(_drum ? _drum : (_drum = DrumClip()), 1f);
        public static void Bell() => Play(_bell ? _bell : (_bell = BellClip()), 0.9f);
        public static void Ignite() => Play(_ignite ? _ignite : (_ignite = IgniteClip()), 0.6f);

        /// <summary>Tiếng trống đồng: thân trầm hạ cao độ nhanh + tiếng "keng" kim loại của mặt đồng + tiếng gõ.</summary>
        static AudioClip DrumClip()
        {
            const int rate = 44100; float len = 1.6f;
            var data = new float[(int)(len * rate)];
            var rnd = new System.Random(7);
            float ph = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float f = 70f + 60f * Mathf.Exp(-t * 18f);                // cao độ hạ dần như trống thật
                ph += 2 * Mathf.PI * f / rate;
                float body = Mathf.Sin(ph) * Mathf.Exp(-t * 3.2f);
                float metal = (Mathf.Sin(2 * Mathf.PI * 523f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 811f * t) * 0.35f
                               + Mathf.Sin(2 * Mathf.PI * 1187f * t) * 0.2f) * Mathf.Exp(-t * 2.4f) * 0.22f;
                float hit = ((float)rnd.NextDouble() * 2 - 1) * Mathf.Exp(-t * 60f) * 0.5f;
                data[i] = (body * 0.8f + metal + hit) * Mathf.Min(1f, t / 0.002f) * 0.7f;
            }
            var c = AudioClip.Create("drum", data.Length, 1, rate, false); c.SetData(data, 0); return c;
        }

        /// <summary>Tiếng chuông chùa: các bội âm không điều hòa của chuông đồng, ngân dài và "đập" nhẹ.</summary>
        static AudioClip BellClip()
        {
            const int rate = 44100; float len = 5f, f0 = 146f;
            (float r, float a, float d)[] partials = { (0.5f, 0.45f, 0.35f), (1f, 1f, 0.6f), (1.19f, 0.55f, 0.8f), (1.5f, 0.4f, 1.1f), (2f, 0.35f, 1.3f), (2.52f, 0.25f, 1.8f), (3.36f, 0.15f, 2.6f) };
            var data = new float[(int)(len * rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, s = 0;
                foreach (var p in partials) s += p.a * Mathf.Sin(2 * Mathf.PI * f0 * p.r * t) * Mathf.Exp(-t * p.d);
                s *= 1f + 0.15f * Mathf.Sin(2 * Mathf.PI * 1.7f * t);    // nhịp "ngân" của chuông lớn
                data[i] = s * Mathf.Min(1f, t / 0.004f) * 0.22f;
            }
            var c = AudioClip.Create("bell", data.Length, 1, rate, false); c.SetData(data, 0); return c;
        }

        /// <summary>Tiếng "phụt" nhẹ khi lửa bén: nhiễu lọc thấp, tăng rồi tắt.</summary>
        static AudioClip IgniteClip()
        {
            const int rate = 44100; float len = 0.7f;
            var data = new float[(int)(len * rate)];
            var rnd = new System.Random(3); float y = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                y += (((float)rnd.NextDouble() * 2 - 1) - y) * 0.08f;     // lọc thấp
                float env = Mathf.Min(1f, t / 0.05f) * Mathf.Exp(-t * 6f);
                data[i] = y * env * 2.2f;
            }
            var c = AudioClip.Create("ignite", data.Length, 1, rate, false); c.SetData(data, 0); return c;
        }

        static AudioClip Ok => _ok ? _ok : (_ok = Tones("ok", new[] { (880f, 0f, 0.18f), (1318.5f, 0.09f, 0.35f) }));
        static AudioClip WrongClip => _wrong ? _wrong : (_wrong = Tones("wrong", new[] { (311f, 0f, 0.16f), (233f, 0.12f, 0.28f) }, 0.55f));
        static AudioClip BadgeClip => _badge ? _badge : (_badge = Tones("badge", new[] { (523.3f, 0f, 0.2f), (659.3f, 0.12f, 0.2f), (784f, 0.24f, 0.2f), (1046.5f, 0.36f, 0.6f) }));
        static AudioClip Found => _found ? _found : (_found = Tones("found", new[] { (1568f, 0f, 0.5f) }, 0.4f));

        /// <summary>Ghép các nốt (tần số, thời điểm bắt đầu, độ dài) thành clip; âm sắc kiểu chuông (sóng sin + bội âm, tắt dần).</summary>
        static AudioClip Tones(string name, (float f, float start, float len)[] notes, float gain = 0.5f)
        {
            const int rate = 44100;
            float total = 0; foreach (var n in notes) total = Mathf.Max(total, n.start + n.len);
            var data = new float[Mathf.CeilToInt(total * rate) + 1];
            foreach (var n in notes)
            {
                int s0 = (int)(n.start * rate), len = (int)(n.len * rate);
                for (int i = 0; i < len && s0 + i < data.Length; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * 5.5f / n.len);
                    float w = Mathf.Sin(2 * Mathf.PI * n.f * t) + 0.35f * Mathf.Sin(4 * Mathf.PI * n.f * t) + 0.12f * Mathf.Sin(6 * Mathf.PI * n.f * t);
                    data[s0 + i] += w * env * gain * 0.6f;
                }
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    /// <summary>Pháo giấy trên một canvas phủ toàn màn hình (không chặn chạm), tự hủy sau ~2,5 s.</summary>
    public class Confetti : MonoBehaviour
    {
        struct Bit { public RectTransform rt; public Vector2 v; public float spin, wobble; }
        Bit[] bits; float age;
        static readonly Color[] Palette =
        {
            new Color32(0xF2, 0xC9, 0x4C, 0xFF), new Color32(0xC9, 0x8A, 0x1B, 0xFF), new Color32(0xFF, 0xF1, 0xC2, 0xFF),
            new Color32(0x8C, 0x5A, 0x2B, 0xFF), new Color32(0x5F, 0xB0, 0x9A, 0xFF),
        };

        public static void Burst(int count = 70)
        {
            var canvas = UIFactory.CreateCanvas("ConfettiCanvas", 500);
            Object.Destroy(canvas.GetComponent<GraphicRaycaster>());
            var c = canvas.gameObject.AddComponent<Confetti>();
            c.bits = new Bit[count];
            for (int i = 0; i < count; i++)
            {
                var img = UIFactory.Panel("Bit", canvas.transform, Palette[Random.Range(0, Palette.Length)]);
                img.sprite = UiTheme.Rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 8f; img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.62f);
                rt.sizeDelta = new Vector2(Random.Range(14f, 24f), Random.Range(26f, 40f));
                rt.anchoredPosition = Random.insideUnitCircle * 40f;
                rt.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                float ang = Random.Range(20f, 160f) * Mathf.Deg2Rad, sp = Random.Range(900f, 1800f);
                c.bits[i] = new Bit { rt = rt, v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp, spin = Random.Range(-540f, 540f), wobble = Random.Range(0f, 6f) };
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; age += dt;
            for (int i = 0; i < bits.Length; i++)
            {
                ref var b = ref bits[i];
                b.v.y -= 2600f * dt;                       // trọng lực
                b.v *= Mathf.Exp(-1.6f * dt);              // lực cản không khí
                b.rt.anchoredPosition += (b.v + new Vector2(Mathf.Sin(age * 8 + b.wobble) * 60f, 0)) * dt;
                b.rt.localRotation *= Quaternion.Euler(0, 0, b.spin * dt);
                var s = b.rt.localScale; s.y = Mathf.Abs(Mathf.Cos(age * 6 + b.wobble)); b.rt.localScale = s; // lật như giấy
            }
            if (age > 2.0f)
            {
                var cg = GetComponent<CanvasGroup>() ? GetComponent<CanvasGroup>() : gameObject.AddComponent<CanvasGroup>();
                cg.alpha = Mathf.Clamp01(1f - (age - 2.0f) / 0.5f);
            }
            if (age > 2.5f) Destroy(gameObject);
        }
    }
}
