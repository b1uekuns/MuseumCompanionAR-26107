using System.Collections.Generic;
using MuseumCompanion.Core;
using MuseumCompanion.UI;
using UnityEngine;

namespace MuseumCompanion.Interaction
{
    /// <summary>
    /// Tương tác "chạm vào hiện vật" (tuần 7), theo ArtifactData.tapAction:
    /// - drum: tiếng trống đồng, mô hình nảy nhẹ, vòng sóng lan trên mặt trống;
    /// - bell: tiếng chuông ngân, chuông đung đưa quanh quai, vòng sóng lan ra;
    /// - lamp: thắp / tắt các ngọn lửa ở ArtifactData.lightPoints (lửa lập lòe, có ánh sáng).
    /// Gắn lên gốc mô hình (ExhibitTarget); ModelInteraction gọi Tap() khi người dùng chạm vào mô hình (không trúng điểm vàng).
    /// </summary>
    public class ArtifactTapFx : MonoBehaviour
    {
        public static string Hint(ArtifactData a) => a == null ? null : a.tapAction switch
        {
            "drum" => "Chạm vào trống để nghe tiếng trống đồng",
            "bell" => "Chạm vào chuông để nghe chuông ngân",
            "lamp" => "Chạm vào đèn để thắp 4 ngọn lửa",
            _ => null,
        };

        ArtifactData artifact;
        Transform model;                 // con "Model" của prefab (đung đưa chuông, nảy trống)
        Quaternion modelRot; Vector3 modelPos;
        Bounds localBounds;
        float swingT = -1, bounceT = -1;
        readonly List<Flame> flames = new List<Flame>();
        bool lit;

        public static ArtifactTapFx Attach(GameObject root, ArtifactData a)
        {
            if (a == null || string.IsNullOrEmpty(a.tapAction)) return null;
            var fx = root.AddComponent<ArtifactTapFx>();
            fx.artifact = a;
            fx.model = root.transform.Find("Model") ?? (root.transform.childCount > 0 ? root.transform.GetChild(0) : null);
            if (fx.model) { fx.modelRot = fx.model.localRotation; fx.modelPos = fx.model.localPosition; }
            var box = root.GetComponent<BoxCollider>();
            fx.localBounds = box ? new Bounds(box.center, box.size) : new Bounds(Vector3.up * 0.1f, Vector3.one * 0.2f);
            if (a.tapAction == "lamp")
                foreach (var p in a.lightPoints) fx.flames.Add(Flame.Create(root.transform, p, fx.localBounds.size.magnitude));
            return fx;
        }

        public bool Lit => lit;

        public void Tap()
        {
            EvalLog.Write("tap_action", artifact.id, artifact.tapAction);
            switch (artifact.tapAction)
            {
                case "drum":
                    Fx.Drum(); bounceT = 0;
                    Ring.Spawn(transform, new Vector3(localBounds.center.x, localBounds.max.y + 0.002f, localBounds.center.z),
                               Mathf.Max(localBounds.size.x, localBounds.size.z), true);
                    break;
                case "bell":
                    Fx.Bell(); swingT = 0;
                    Ring.Spawn(transform, localBounds.center, localBounds.size.y, false);
                    break;
                case "lamp":
                    lit = !lit;
                    if (lit) Fx.Ignite();
                    foreach (var f in flames) f.SetLit(lit);
                    break;
            }
        }

        void OnDisable()
        {
            // mất thẻ: tắt lửa, dừng đung đưa
            lit = false; foreach (var f in flames) if (f) f.SetLit(false, true);
            swingT = bounceT = -1;
            if (model) { model.localRotation = modelRot; model.localPosition = modelPos; if (artifact.tapAction == "drum") model.localScale = Vector3.one; }
        }

        void Update()
        {
            if (!model) return;
            float dt = Time.unscaledDeltaTime;
            if (swingT >= 0)
            {
                swingT += dt;
                float ang = 5f * Mathf.Exp(-swingT / 1.3f) * Mathf.Sin(2 * Mathf.PI * 0.85f * swingT);
                var pivot = new Vector3(localBounds.center.x, localBounds.max.y, localBounds.center.z); // treo ở quai
                var r = Quaternion.AngleAxis(ang, Vector3.right);
                model.localRotation = r * modelRot;
                model.localPosition = pivot + r * (modelPos - pivot);
                if (swingT > 5f) { swingT = -1; model.localRotation = modelRot; model.localPosition = modelPos; }
            }
            if (bounceT >= 0)
            {
                bounceT += dt;
                float k = 1f + 0.05f * Mathf.Exp(-bounceT * 9f) * Mathf.Sin(bounceT * 45f);
                model.localScale = new Vector3(1f / Mathf.Sqrt(k), k, 1f / Mathf.Sqrt(k));
                if (bounceT > 0.6f) { bounceT = -1; model.localScale = Vector3.one; }
            }
        }

        // ---------------- vòng sóng âm ----------------
        class Ring : MonoBehaviour
        {
            static Texture2D _tex;
            Material mat; float age, size; bool flat;

            public static void Spawn(Transform parent, Vector3 localPos, float size, bool flat)
            {
                for (int i = 0; i < 3; i++)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(go.GetComponent<Collider>());
                    go.name = "SoundRing";
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = localPos;
                    var r = go.AddComponent<Ring>();
                    r.size = size; r.flat = flat; r.age = -i * 0.18f;
                    r.mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Tex };
                    go.GetComponent<Renderer>().sharedMaterial = r.mat;
                    r.Apply();
                }
            }

            static Texture2D Tex
            {
                get
                {
                    if (_tex) return _tex;
                    const int n = 128; _tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                            float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.1f);
                            _tex.SetPixel(x, y, new Color(1f, 0.86f, 0.45f, a * a));
                        }
                    _tex.Apply();
                    return _tex;
                }
            }

            void Update() { age += Time.unscaledDeltaTime; Apply(); if (age > 1.1f) { Destroy(mat); Destroy(gameObject); } }

            void Apply()
            {
                float t = Mathf.Clamp01(age / 1.1f);
                var r = GetComponent<Renderer>(); r.enabled = age >= 0;
                transform.localScale = Vector3.one * size * Mathf.Lerp(0.35f, 1.6f, t);
                mat.color = new Color(1, 1, 1, (1f - t) * 0.9f);
                if (flat) transform.localRotation = Quaternion.Euler(90, 0, 0);
                else if (Camera.main) transform.rotation = Quaternion.LookRotation(transform.position - Camera.main.transform.position);
            }
        }

        // ---------------- ngọn lửa ----------------
        class Flame : MonoBehaviour
        {
            static Texture2D _tex;
            Material mat; Light glow; float target, cur, seed; Transform quad; float baseSize;

            public static Flame Create(Transform parent, Vector3 localPos, float modelSize)
            {
                var go = new GameObject("Flame");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                var f = go.AddComponent<Flame>();
                f.seed = Random.value * 10f;
                f.baseSize = modelSize * 0.09f;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(go.transform, false);
                f.quad = q.transform;
                f.mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Tex };
                q.GetComponent<Renderer>().sharedMaterial = f.mat;
                f.glow = go.AddComponent<Light>();
                f.glow.type = LightType.Point; f.glow.color = new Color(1f, 0.62f, 0.25f);
                f.glow.range = modelSize * 0.6f; f.glow.intensity = 0;
                f.SetLit(false, true);
                return f;
            }

            static Texture2D Tex
            {
                get
                {
                    if (_tex) return _tex;
                    const int w = 64, h = 128; _tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h;          // v: 0 = đáy lửa
                            float width = Mathf.Lerp(0.85f, 0.05f, Mathf.Pow(v, 0.8f));     // giọt lửa thon lên trên
                            float a = Mathf.Clamp01(1f - Mathf.Abs(u) / Mathf.Max(width, 0.01f)) * Mathf.Clamp01(v * 6f) * Mathf.Clamp01((1f - v) * 1.4f);
                            var c = Color.Lerp(new Color(1f, 0.95f, 0.7f), new Color(1f, 0.45f, 0.08f), Mathf.Clamp01(Mathf.Abs(u) * 1.3f + v * 0.6f));
                            c.a = a;
                            _tex.SetPixel(x, y, c);
                        }
                    _tex.Apply();
                    return _tex;
                }
            }

            public void SetLit(bool on, bool instant = false)
            {
                target = on ? 1f : 0f;
                if (instant) { cur = target; Apply(); }
            }

            void Update()
            {
                cur = Mathf.MoveTowards(cur, target, Time.unscaledDeltaTime * 3f);
                Apply();
            }

            void Apply()
            {
                float t = Time.unscaledTime + seed;
                float flick = 1f + 0.12f * Mathf.Sin(t * 13f) + 0.07f * Mathf.Sin(t * 29f);
                float s = baseSize * cur * flick;
                quad.gameObject.SetActive(cur > 0.01f);
                // tính theo kích thước thế giới để ngọn lửa không bị méo khi mô hình co theo thẻ
                float ls = transform.lossyScale.x; if (ls <= 0) ls = 1;
                quad.localScale = new Vector3(s * 0.55f, s, 1f);
                quad.localPosition = Vector3.up * (s * 0.42f);
                if (Camera.main)
                {
                    var toCam = Camera.main.transform.position - quad.position; toCam.y = 0;   // xoay quanh trục đứng, lửa luôn hướng lên
                    if (toCam.sqrMagnitude > 1e-6f) quad.rotation = Quaternion.LookRotation(-toCam, transform.up);
                }
                glow.intensity = 1.6f * cur * flick;
                glow.range = baseSize * ls * 6f;
            }
        }
    }
}
