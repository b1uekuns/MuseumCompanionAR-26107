using System.Collections.Generic;
using UnityEngine;

namespace MuseumCompanion.Core
{
    /// <summary>
    /// Danh sách toàn bộ hiện vật. File asset phải nằm ở Resources/ArtifactDatabase.asset
    /// (được tạo tự động bởi menu Museum > Content > Import).
    /// </summary>
    [CreateAssetMenu(fileName = "ArtifactDatabase", menuName = "Museum/Artifact Database")]
    public class ArtifactDatabase : ScriptableObject
    {
        public const string ResourcePath = "ArtifactDatabase";

        public List<ArtifactData> artifacts = new List<ArtifactData>();
    }
}
