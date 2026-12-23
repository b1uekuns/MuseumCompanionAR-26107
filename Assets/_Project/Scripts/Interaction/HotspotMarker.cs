using MuseumCompanion.Core;
using UnityEngine;

namespace MuseumCompanion.Interaction
{
    /// <summary>
    /// Điểm chạm trên mô hình: quả cầu nhỏ màu vàng, nhấp nháy nhẹ, có collider để chạm.
    /// Tạo bằng <see cref="SpawnAll"/> sau khi mô hình đã được co theo thẻ.
    /// Chạm vào (xử lý trong ModelInteraction) thì phát ExhibitEvents.HotspotSelected.
    /// </summary>
    public class HotspotMarker : MonoBehaviour
    {
        public ArtifactData Artifact { get; private set; }
        public Hotspot Hotspot { get; private set; }

        static Material _mat;
        Vector3 baseScale;
        float phase;

        /// <summary>Tạo marker cho mọi hotspot của hiện vật. worldSize: đường kính marker (m) trong cảnh AR.</summary>
        public static int SpawnAll(GameObject modelRoot, ArtifactData artifact, float worldSize = 0.012f)
        {
            if (artifact == null || artifact.hotspots == null) return 0;
            float s = modelRoot.transform.lossyScale.x;
            if (s <= 0f) s = 1f;
            int n = 0;
            foreach (var h in artifact.hotspots)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = $"Hotspot_{h.id}";
                go.transform.SetParent(modelRoot.transform, false);
                go.transform.localPosition = h.localPosition;
                go.transform.localScale = Vector3.one * (worldSize / s);
                var col = go.GetComponent<SphereCollider>();
                col.radius = 1.2f; // vùng chạm rộng hơn quả cầu cho dễ bấm
                go.GetComponent<Renderer>().sharedMaterial = SharedMaterial();
                var m = go.AddComponent<HotspotMarker>();
                m.Artifact = artifact;
                m.Hotspot = h;
                m.phase = n * 0.7f;
                n++;
            }
            return n;
        }

        static Material SharedMaterial()
        {
            if (_mat != null) return _mat;
            var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            _mat = new Material(shader) { color = new Color(0.95f, 0.79f, 0.30f) };
            return _mat;
        }

        void Start() => baseScale = transform.localScale;

        void Update()
        {
            float k = 1f + 0.18f * Mathf.Sin((Time.time + phase) * 4f);
            transform.localScale = baseScale * k;
        }

        public void Select()
        {
            Debug.Log($"[Hotspot] {Artifact.id}/{Hotspot.id}");
            ExhibitEvents.RaiseHotspot(Artifact, Hotspot);
        }
    }
}
