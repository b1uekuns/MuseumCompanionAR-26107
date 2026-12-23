using MuseumCompanion.Core;
using UnityEngine;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Giả lập quét thẻ trong Editor (không cần camera/Vuforia):
    /// phím 1–9, 0 = thấy hiện vật thứ 1–10; phím Backspace = mất thẻ.
    /// Tự tắt khi build ra điện thoại.
    /// </summary>
    public class ScanSimulator : MonoBehaviour
    {
#if UNITY_EDITOR
        ArtifactData last;

        void Update()
        {
            for (int i = 0; i < 10; i++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha0 + (i + 1) % 10)) continue;
                var all = ArtifactRegistry.All;
                if (i < all.Count) { last = all[i]; ExhibitEvents.RaiseFound(last); Debug.Log($"[ScanSimulator] Found {last.id}"); }
            }
            if (Input.GetKeyDown(KeyCode.Backspace) && last != null) { ExhibitEvents.RaiseLost(last); Debug.Log("[ScanSimulator] Lost"); }
        }
#endif
    }
}
