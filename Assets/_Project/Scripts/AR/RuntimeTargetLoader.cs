// Chép vào Assets/_Project/Scripts/AR/RuntimeTargetLoader.cs SAU KHI đã import Vuforia.
using MuseumCompanion.Core;
using UnityEngine;
using Vuforia;

namespace MuseumCompanion.AR
{
    /// <summary>
    /// Tạo Image Target lúc chạy từ ảnh thẻ trong Resources/Targets/&lt;targetName&gt;.jpg,
    /// nên KHÔNG cần tải database từ Vuforia Target Manager.
    /// Thêm/sửa thẻ: chỉ cần thay ảnh (bật Read/Write trong import settings, menu Museum > Cards làm sẵn).
    /// </summary>
    public class RuntimeTargetLoader : MonoBehaviour
    {
        /// <summary>Chiều rộng thẻ in (m). Thẻ in khổ A5, 2 thẻ trên một tờ A4 ngang (Tools/CardGen/make_cards.py).
        /// Phải khớp với bản in để mô hình hiện đúng tỉ lệ so với thẻ.</summary>
        public const float CardWidth = 0.135f;

        void Start()
        {
            if (VuforiaApplication.Instance.IsRunning) CreateTargets();
            else VuforiaApplication.Instance.OnVuforiaStarted += CreateTargets;
        }

        void OnDestroy()
        {
            if (VuforiaApplication.Instance != null) VuforiaApplication.Instance.OnVuforiaStarted -= CreateTargets;
        }

        void CreateTargets()
        {
            VuforiaApplication.Instance.OnVuforiaStarted -= CreateTargets;
            foreach (var a in ArtifactRegistry.All)
            {
                var tex = Resources.Load<Texture2D>($"Targets/{a.targetName}");
                if (tex == null) { Debug.LogWarning($"[RuntimeTargetLoader] Thiếu ảnh thẻ Targets/{a.targetName}"); continue; }
                var target = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(tex, CardWidth, a.targetName);
                target.gameObject.name = $"Target_{a.targetName}";
                var exhibit = target.gameObject.AddComponent<ExhibitTarget>();
                Debug.Log($"[RuntimeTargetLoader] Đã tạo target {a.targetName}");
            }
        }
    }
}
