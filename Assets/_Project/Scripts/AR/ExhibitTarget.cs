// Chép vào Assets/_Project/Scripts/AR/ExhibitTarget.cs SAU KHI đã import Vuforia
// (menu Museum > Setup > Install Vuforia scene làm việc này tự động).
using System.Collections;
using MuseumCompanion.Core;
using UnityEngine;
using Vuforia;

namespace MuseumCompanion.AR
{
    /// <summary>
    /// Gắn lên mỗi Image Target. Tìm hiện vật theo tên target, tạo mô hình co theo thẻ,
    /// hiện/ẩn theo trạng thái nhận diện và phát ExhibitEvents cho giao diện, trò chơi.
    /// </summary>
    [RequireComponent(typeof(ObserverBehaviour))]
    public class ExhibitTarget : MonoBehaviour
    {
        [Tooltip("Cạnh lớn nhất của mô hình so với chiều rộng thẻ")]
        [SerializeField] float fitRatio = 0.8f;
        [Tooltip("Chờ trước khi ẩn khi mất thẻ, tránh nhấp nháy")]
        [SerializeField] float lostDelay = 0.5f;

        ObserverBehaviour observer;
        ArtifactData artifact;
        GameObject model;
        Coroutine lostRoutine;
        CardPresence presence;

        void Awake()
        {
            observer = GetComponent<ObserverBehaviour>();
            observer.OnTargetStatusChanged += OnStatusChanged;

            if (!ArtifactRegistry.TryGetByTarget(observer.TargetName, out artifact))
            {
                Debug.LogWarning($"[ExhibitTarget] Không có hiện vật nào có targetName = '{observer.TargetName}'");
                return;
            }
            presence = new CardPresence(artifact, on =>
            {
                if (model) model.SetActive(on);
                Debug.Log($"[ExhibitTarget] {(on ? "Found" : "Hide")} {artifact.id}");
            });
            if (artifact.modelPrefab != null)
            {
                model = Instantiate(artifact.modelPrefab, transform);
                FitToCard(model);
                MuseumCompanion.Interaction.ArtifactTapFx.Attach(model, artifact);                // chạm: trống, chuông, đèn (tuần 7)
                model.AddComponent<MuseumCompanion.Interaction.ModelInteraction>().CaptureBase(); // xoay, phóng to (Đức)
                MuseumCompanion.Interaction.HotspotMarker.SpawnAll(model, artifact);              // điểm chạm (Đức, tuần 3)
                model.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (observer) observer.OnTargetStatusChanged -= OnStatusChanged;
            presence?.Dispose();
        }

        /// <summary>Co mô hình (kích thước thật) để cạnh lớn nhất = fitRatio × chiều rộng thẻ, đặt đáy lên mặt thẻ.</summary>
        void FitToCard(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float maxSize = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float scale = RuntimeTargetLoader.CardWidth * fitRatio / Mathf.Max(maxSize, 1e-4f);
            go.transform.localScale = Vector3.one * scale;
            go.transform.localPosition = Vector3.zero; // prefab có gốc ở tâm đáy nên đáy nằm đúng trên mặt thẻ
        }

        void OnStatusChanged(ObserverBehaviour b, TargetStatus status)
        {
            if (presence == null) return;
            bool tracked = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
            if (tracked)
            {
                if (lostRoutine != null) { StopCoroutine(lostRoutine); lostRoutine = null; }
                presence.Track(status.Status == Status.TRACKED);
            }
            else
            {
                presence.OutOfView();
                if (presence.Shown && lostRoutine == null) lostRoutine = StartCoroutine(HideAfterDelay());
            }
        }

        IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(lostDelay);
            lostRoutine = null;
            presence.Hide();
        }
    }
}
