using UnityEngine;
using UnityEngine.EventSystems;

namespace MuseumCompanion.Interaction
{
    /// <summary>
    /// Xoay / phóng to mô hình hiện vật trên thẻ, kiểu "bàn xoay" (turntable):
    /// - 1 ngón vuốt ngang: xoay quanh trục đứng của thẻ (không giới hạn), có quán tính khi nhấc tay.
    /// - 1 ngón vuốt dọc: nghiêng mô hình về phía người xem, giới hạn ±maxPitch nên không bao giờ bị lộn ngược.
    /// - 2 ngón chụm/mở: phóng to/thu nhỏ quanh tâm mô hình. Chạm 2 lần: trở về ban đầu (có chuyển động).
    /// - Chạm 1 lần vào quả cầu vàng (HotspotMarker): xem thông tin điểm chạm.
    /// Mọi chuyển động được làm mượt; tốc độ xoay tính theo bề rộng màn hình nên giống nhau trên mọi máy.
    /// Khi mô hình xuất hiện: mọc lên từ mặt thẻ rồi tự xoay chậm cho đến khi người dùng chạm vào.
    /// Editor: kéo chuột trái = xoay/nghiêng, lăn chuột = phóng to, chuột phải = về ban đầu.
    /// </summary>
    public class ModelInteraction : MonoBehaviour
    {
        public static ModelInteraction Active { get; private set; }

        ArtifactTapFx tapFx;

        [SerializeField] float degreesPerScreenWidth = 300f;
        [SerializeField] float maxPitch = 70f;
        [SerializeField] float minScale = 0.5f;
        [SerializeField] float maxScale = 2.5f;
        [SerializeField] float doubleTapTime = 0.3f;
        [SerializeField] float idleSpin = 14f;      // độ/giây trước lần chạm đầu
        [SerializeField] float introTime = 0.45f;

        Vector3 baseScale, basePosition, localCenter;
        Quaternion baseRotation;
        bool captured;

        float yaw, pitch, zoom = 1f;                 // hiện tại (đã làm mượt)
        float tYaw, tPitch, tZoom = 1f;              // đích
        float yawVel;                                // quán tính (độ/giây)
        bool dragging, touchedOnce;
        float intro = 1f, lastDisabled = -10f, lastTapTime = -1f;
        Vector3 pitchAxis = Vector3.right;           // trong hệ toạ độ của thẻ

        // theo dõi chạm
        Vector2 downPos; float downMoved; int lastCount;

        /// <summary>Ghi lại tỉ lệ và hướng ban đầu (gọi sau khi đã co mô hình theo thẻ).</summary>
        public void CaptureBase()
        {
            baseScale = transform.localScale;
            baseRotation = transform.localRotation;
            basePosition = transform.localPosition;
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                localCenter = transform.InverseTransformPoint(b.center);
            }
            yaw = tYaw = pitch = tPitch = 0; zoom = tZoom = 1;
            tapFx = GetComponent<ArtifactTapFx>();
            captured = true;
        }

        void OnEnable()
        {
            Active = this;
            if (Time.unscaledTime - lastDisabled > 1.5f) intro = 0f; // chỉ chạy hiệu ứng khi thẻ mới xuất hiện, không khi nhấp nháy
            Apply();
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
            lastDisabled = Time.unscaledTime;
            dragging = false;
        }

        public void ResetView()
        {
            tYaw = Mathf.Round(yaw / 360f) * 360f; tPitch = 0; tZoom = 1; yawVel = 0;
        }

        void Update()
        {
            if (!captured) return;
            float dt = Time.unscaledDeltaTime;
            if (Active == this)
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                HandleMouse();
#endif
                HandleTouch();
            }

            if (!dragging)
            {
                if (Mathf.Abs(yawVel) > 0.5f) { tYaw += yawVel * dt; yawVel *= Mathf.Exp(-3.5f * dt); }
                else yawVel = 0;
                if (!touchedOnce && intro >= 1f) tYaw += idleSpin * dt;
            }
            float k = 1f - Mathf.Exp(-16f * dt);
            yaw = Mathf.Lerp(yaw, tYaw, k);
            pitch = Mathf.Lerp(pitch, tPitch, k);
            zoom = Mathf.Lerp(zoom, tZoom, k);
            if (intro < 1f) intro = Mathf.Min(1f, intro + dt / introTime);

            // trục nghiêng = hướng "phải" của camera chiếu lên mặt thẻ (nghiêng về phía người xem), làm mượt
            var cam = Camera.main;
            if (cam && transform.parent)
            {
                var r = transform.parent.InverseTransformDirection(cam.transform.right); r.y = 0;
                if (r.sqrMagnitude > 1e-4f) pitchAxis = Vector3.Slerp(pitchAxis, r.normalized, 1f - Mathf.Exp(-6f * dt)).normalized;
            }
            Apply();
        }

        void Apply()
        {
            if (!captured) return;
            float e = intro >= 1f ? 1f : EaseOutBack(intro);
            var q = Quaternion.AngleAxis(pitch, pitchAxis) * Quaternion.AngleAxis(yaw, Vector3.up) * baseRotation;
            Vector3 bs = baseScale;
            Vector3 s = bs * zoom;
            Vector3 center = basePosition + baseRotation * Vector3.Scale(bs, localCenter); // tâm mô hình khi ở trạng thái ban đầu
            Vector3 c = Vector3.LerpUnclamped(basePosition, center, e);                          // hiệu ứng: mọc lên từ mặt thẻ
            transform.localRotation = q;
            transform.localScale = s * Mathf.Max(e, 0.001f);
            transform.localPosition = c - q * Vector3.Scale(s * e, localCenter);
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
        }

        // ---------------- đầu vào ----------------
        float DegPerPixel => degreesPerScreenWidth / Mathf.Max(1, Screen.width);

        void BeginDrag() { dragging = true; touchedOnce = true; yawVel = 0; tYaw = yaw; }

        void Drag(Vector2 delta, float dt)
        {
            float dy = -delta.x * DegPerPixel, dp = delta.y * DegPerPixel;
            tYaw += dy;
            tPitch = Mathf.Clamp(tPitch + dp, -maxPitch, maxPitch);
            if (dt > 0) yawVel = Mathf.Lerp(yawVel, dy / dt, 0.4f);
        }

        void HandleTouch()
        {
            int n = Input.touchCount;
            bool countChanged = n != lastCount;
            lastCount = n;
            if (n == 0) { dragging = false; return; }

            if (n == 1)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began)
                {
                    if (IsOverUI(t.fingerId)) { downMoved = float.MaxValue; return; }
                    downPos = t.position; downMoved = 0; BeginDrag();
                    return;
                }
                if (downMoved == float.MaxValue) return;                     // bắt đầu trên giao diện
                if (t.phase == TouchPhase.Moved && !countChanged)
                {
                    downMoved = Mathf.Max(downMoved, (t.position - downPos).magnitude);
                    if (!dragging) BeginDrag();
                    Drag(t.deltaPosition, Time.unscaledDeltaTime);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    dragging = false;
                    bool tap = downMoved < Screen.width * 0.02f;               // tổng quãng di chuyển nhỏ = chạm, không phải vuốt
                    if (tap)
                    {
                        yawVel = 0;
                        if (TrySelectHotspot(t.position)) { lastTapTime = -1f; return; }
                        if (TryTapModel(t.position)) { lastTapTime = -1f; return; }
                        if (Time.unscaledTime - lastTapTime < doubleTapTime) { ResetView(); lastTapTime = -1f; }
                        else lastTapTime = Time.unscaledTime;
                    }
                }
            }
            else if (n == 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                dragging = true; yawVel = 0; downMoved = float.MaxValue;   // không tính là chạm khi nhấc tay
                if (IsOverUI(a.fingerId) || IsOverUI(b.fingerId) || countChanged) return;
                float prev = ((a.position - a.deltaPosition) - (b.position - b.deltaPosition)).magnitude;
                float cur = (a.position - b.position).magnitude;
                if (prev > 1f) tZoom = Mathf.Clamp(tZoom * cur / prev, minScale, maxScale);
            }
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        Vector3 lastMouse, downMouse;
        bool mouseOnUI;
        void HandleMouse()
        {
            if (Input.touchCount > 0) return;
            if (Input.GetMouseButtonDown(0))
            {
                mouseOnUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                lastMouse = downMouse = Input.mousePosition;
                if (!mouseOnUI) BeginDrag();
            }
            if (mouseOnUI) { if (Input.GetMouseButtonUp(0)) mouseOnUI = false; return; }
            if (Input.GetMouseButton(0)) { Drag(Input.mousePosition - lastMouse, Time.unscaledDeltaTime); lastMouse = Input.mousePosition; }
            if (Input.GetMouseButtonUp(0))
            {
                dragging = false;
                if ((Input.mousePosition - downMouse).sqrMagnitude < 25f) { yawVel = 0; if (!TrySelectHotspot(Input.mousePosition)) TryTapModel(Input.mousePosition); }
            }
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) tZoom = Mathf.Clamp(tZoom * (1f + wheel * 0.1f), minScale, maxScale);
            if (Input.GetMouseButtonDown(1)) ResetView();
        }
#endif

        /// <summary>Bắn tia từ camera qua điểm chạm; trúng HotspotMarker của mô hình này thì chọn nó.</summary>
        bool TrySelectHotspot(Vector2 screenPos)
        {
            var cam = Camera.main;
            if (!cam) return false;
            // RaycastAll: vùng chạm (BoxCollider) của mô hình không che mất điểm vàng nằm trên bề mặt
            HotspotMarker best = null; float bestD = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(cam.ScreenPointToRay(screenPos), 10f))
                if (hit.collider.TryGetComponent<HotspotMarker>(out var marker) && marker.transform.IsChildOf(transform) && hit.distance < bestD)
                { best = marker; bestD = hit.distance; }
            if (best == null) return false;
            best.Select();
            return true;
        }

        /// <summary>Chạm trúng mô hình (không phải điểm vàng): chạy tương tác của hiện vật (trống, chuông, đèn).</summary>
        bool TryTapModel(Vector2 screenPos)
        {
            var cam = Camera.main;
            if (!cam || tapFx == null) return false;
            foreach (var hit in Physics.RaycastAll(cam.ScreenPointToRay(screenPos), 10f))
                if (hit.collider.transform == transform) { tapFx.Tap(); return true; }
            return false;
        }

        static bool IsOverUI(int fingerId) =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
    }
}
