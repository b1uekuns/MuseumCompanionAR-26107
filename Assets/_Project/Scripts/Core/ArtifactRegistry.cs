using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MuseumCompanion.Core
{
    /// <summary>
    /// Điểm truy cập dữ liệu hiện vật cho mọi script.
    /// Ví dụ: ArtifactRegistry.TryGetByTarget(targetName, out var artifact)
    /// Không cần đặt vào scene: tự nạp database từ Resources ở lần gọi đầu tiên.
    /// </summary>
    public static class ArtifactRegistry
    {
        static ArtifactDatabase _db;
        static Dictionary<string, ArtifactData> _byId;
        static Dictionary<string, ArtifactData> _byTarget;
        static List<ArtifactData> _ordered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _db = null; _byId = null; _byTarget = null; _ordered = null;
        }

        static void EnsureLoaded()
        {
            if (_ordered != null) return;

            _db = Resources.Load<ArtifactDatabase>(ArtifactDatabase.ResourcePath);
            _byId = new Dictionary<string, ArtifactData>(StringComparer.OrdinalIgnoreCase);
            _byTarget = new Dictionary<string, ArtifactData>(StringComparer.OrdinalIgnoreCase);
            _ordered = new List<ArtifactData>();

            if (_db == null)
            {
                Debug.LogError("[ArtifactRegistry] Không tìm thấy Resources/ArtifactDatabase.asset. Chạy menu Museum > Content > Import.");
                return;
            }

            foreach (var a in _db.artifacts.Where(a => a != null))
            {
                if (string.IsNullOrEmpty(a.id))
                {
                    Debug.LogWarning($"[ArtifactRegistry] Hiện vật '{a.name}' chưa có id.");
                    continue;
                }
                if (!_byId.TryAdd(a.id, a))
                    Debug.LogWarning($"[ArtifactRegistry] Trùng id: {a.id}");
                if (!string.IsNullOrEmpty(a.targetName) && !_byTarget.TryAdd(a.targetName, a))
                    Debug.LogWarning($"[ArtifactRegistry] Trùng targetName: {a.targetName}");
                _ordered.Add(a);
            }
            _ordered.Sort((x, y) => x.order.CompareTo(y.order));
        }

        /// <summary>Tất cả hiện vật, sắp theo thứ tự trò chơi truy tìm.</summary>
        public static IReadOnlyList<ArtifactData> All { get { EnsureLoaded(); return _ordered; } }

        /// <summary>Chỉ các hiện vật bắt buộc (isCore = true).</summary>
        public static IEnumerable<ArtifactData> Core => All.Where(a => a.isCore);

        public static IEnumerable<ArtifactData> InZone(MuseumZone zone) => All.Where(a => a.zone == zone);

        public static bool TryGetById(string id, out ArtifactData artifact)
        {
            EnsureLoaded();
            artifact = null;
            return id != null && _byId.TryGetValue(id, out artifact);
        }

        /// <summary>Tìm hiện vật theo tên Image Target của Vuforia.</summary>
        public static bool TryGetByTarget(string targetName, out ArtifactData artifact)
        {
            EnsureLoaded();
            artifact = null;
            return targetName != null && _byTarget.TryGetValue(targetName, out artifact);
        }

        /// <summary>Hiện vật kế tiếp theo thứ tự (null nếu là cái cuối).</summary>
        public static ArtifactData NextAfter(ArtifactData current, bool coreOnly = true)
        {
            var list = coreOnly ? Core.ToList() : All.ToList();
            if (current == null) return list.FirstOrDefault();
            int i = list.IndexOf(current);
            return i >= 0 && i + 1 < list.Count ? list[i + 1] : null;
        }
    }
}
