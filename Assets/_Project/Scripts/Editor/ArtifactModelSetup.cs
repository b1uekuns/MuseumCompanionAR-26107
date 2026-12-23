using System.Collections.Generic;
using System.IO;
using MuseumCompanion.Core;
using UnityEditor;
using UnityEngine;

namespace MuseumCompanion.EditorTools
{
    /// <summary>
    /// Tạo vật liệu, prefab cho mô hình trong Art/Models và gán vào ArtifactData.
    /// Quy ước: file mô hình tên = id hiện vật (vd. dongson_drum_ngoclu.obj/.fbx);
    /// tên vật liệu trong file mô hình khớp với bảng MaterialDefs bên dưới.
    /// </summary>
    public static class ArtifactModelSetup
    {
        const string ModelDir = "Assets/_Project/Art/Models";
        const string TexDir = "Assets/_Project/Art/Textures";
        const string MatDir = "Assets/_Project/Art/Materials";
        const string PrefabDir = "Assets/_Project/Prefabs";

        class MatDef
        {
            public string albedo, normal;
            public Color color = Color.white;
            public float metallic, smoothness = 0.5f;
        }

        static readonly Dictionary<string, MatDef> MaterialDefs = new Dictionary<string, MatDef>
        {
            ["drum_face"] = new MatDef { albedo = "dongson_drum_ngoclu_face_albedo", normal = "dongson_drum_ngoclu_face_normal", metallic = 0.75f, smoothness = 0.45f },
            ["drum_body"] = new MatDef { albedo = "dongson_drum_ngoclu_body_albedo", normal = "dongson_drum_ngoclu_body_normal", metallic = 0.75f, smoothness = 0.45f },
            ["drum_inner"] = new MatDef { color = new Color(0.18f, 0.19f, 0.14f), metallic = 0.6f, smoothness = 0.3f },
            // Tuần 3
            ["jar_body"] = new MatDef { albedo = "dongson_jar_daothinh_body_albedo", normal = "dongson_jar_daothinh_body_normal", metallic = 0.75f, smoothness = 0.4f },
            ["jar_lid"] = new MatDef { albedo = "dongson_jar_daothinh_lid_albedo", normal = "dongson_jar_daothinh_lid_normal", metallic = 0.75f, smoothness = 0.4f },
            ["axe_bronze"] = new MatDef { albedo = "dongson_axe_albedo", normal = "dongson_axe_normal", metallic = 0.8f, smoothness = 0.5f },
            ["axe_socket"] = new MatDef { color = new Color(0.08f, 0.08f, 0.06f), metallic = 0.5f, smoothness = 0.2f },
            ["ly_celadon_in"] = new MatDef { albedo = "ceramic_ly_celadon_bowl_in_albedo", normal = "ceramic_ly_celadon_bowl_in_normal", smoothness = 0.85f },
            ["ly_celadon_out"] = new MatDef { albedo = "ceramic_ly_celadon_bowl_out_albedo", smoothness = 0.85f },
            ["chudau_glaze"] = new MatDef { albedo = "ceramic_chudau_vase_albedo", smoothness = 0.8f },
            ["chudau_inner"] = new MatDef { color = new Color(0.86f, 0.85f, 0.80f), smoothness = 0.7f },
            ["chudau_foot"] = new MatDef { color = new Color(0.62f, 0.45f, 0.32f), smoothness = 0.2f },
            // Tuần 4
            ["spear_bronze"] = new MatDef { albedo = "dongson_spear_albedo", normal = "dongson_spear_normal", metallic = 0.8f, smoothness = 0.5f },
            ["spear_socket"] = new MatDef { color = new Color(0.08f, 0.08f, 0.06f), metallic = 0.5f, smoothness = 0.2f },
            ["teapot_glaze"] = new MatDef { albedo = "ceramic_battrang_teapot_albedo", smoothness = 0.8f },
            ["teapot_inner"] = new MatDef { color = new Color(0.80f, 0.76f, 0.66f), smoothness = 0.6f },
            ["teapot_foot"] = new MatDef { color = new Color(0.55f, 0.45f, 0.36f), smoothness = 0.2f },
            ["tran_glaze"] = new MatDef { albedo = "ceramic_tran_brown_vase_albedo", normal = "ceramic_tran_brown_vase_normal", smoothness = 0.7f },
            ["tran_inner"] = new MatDef { color = new Color(0.45f, 0.27f, 0.14f), smoothness = 0.5f },
            ["tran_foot"] = new MatDef { color = new Color(0.62f, 0.48f, 0.34f), smoothness = 0.2f },
            ["celadon"] = new MatDef { color = new Color(0.62f, 0.74f, 0.62f), metallic = 0f, smoothness = 0.8f },
        };

        [MenuItem("Museum/Art/Setup models (materials + prefabs)", priority = 30)]
        public static void SetupAll()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            FixNormalMaps();

            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Real/")) continue;   // mô hình của Đức: xem RealModelSetup
                if (SetupModel(path)) n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtifactModelSetup] Đã xử lý {n} mô hình.");
            // Trống, thạp đã thay bằng mô hình thật (RealModelSetup đặt điểm chạm theo anchor);
            // PlaceDrumHotspots/PlaceJarHotspots chỉ dùng cho mô hình tự dựng cũ.
        }

        static void FixNormalMaps()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool isNormal = path.Contains("_normal");
                bool changed = false;
                if (isNormal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
                if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
        }

        static Material GetOrCreateMaterial(string name)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (MaterialDefs.TryGetValue(name, out var d))
            {
                mat.color = d.color;
                mat.SetFloat("_Metallic", d.metallic);
                mat.SetFloat("_Glossiness", d.smoothness);
                if (d.albedo != null) mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{d.albedo}.png");
                if (d.normal != null)
                {
                    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{d.normal}.png"));
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static bool SetupModel(string modelPath)
        {
            string id = Path.GetFileNameWithoutExtension(modelPath);
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);

            // Gắn vật liệu của project vào các slot vật liệu trong file mô hình
            var src = AssetDatabase.LoadAllAssetsAtPath(modelPath);
            var slotNames = new HashSet<string>();
            foreach (var o in src)
                if (o is Renderer r) foreach (var m in r.sharedMaterials) if (m) slotNames.Add(m.name);
            foreach (var slot in importer.GetExternalObjectMap().Keys) slotNames.Add(slot.name);
            foreach (var slot in slotNames)
            {
                var mat = GetOrCreateMaterial(slot);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slot), mat);
            }
            importer.SaveAndReimport();

            // Prefab: gốc rỗng tên = id, mô hình là con (giữ kích thước thật)
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject(id);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            string prefabPath = $"{PrefabDir}/{id}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            // Gán vào ArtifactData nếu id trùng
            if (ArtifactRegistry.TryGetById(id, out var artifact))
            {
                artifact.modelPrefab = prefab;
                EditorUtility.SetDirty(artifact);
                Debug.Log($"[ArtifactModelSetup] {id}: đã gán prefab vào ArtifactData.");
            }
            else Debug.Log($"[ArtifactModelSetup] {id}: đã tạo prefab (không có ArtifactData trùng id).");
            return true;
        }

        /// <summary>Điểm chạm của thạp: mặt nắp, một cặp tượng, băng thuyền trên thân (khớp build_jar trong lathe_models.py).</summary>
        static void PlaceJarHotspots()
        {
            if (!ArtifactRegistry.TryGetById("dongson_jar_daothinh", out var jar) || jar.modelPrefab == null) return;
            const float lidTop = 0.917f;                  // body_top 0,882 + vành nắp 0,035
            float c = 0.20f * Mathf.Cos(Mathf.PI / 4f);   // tượng đặt ở bán kính 0,20 m, góc 45° + k·90°
            foreach (var h in jar.hotspots)
            {
                h.localPosition = h.id switch
                {
                    "sun12" => new Vector3(0, lidTop, 0),
                    "couples" => new Vector3(c, lidTop + 0.035f, c),
                    "boats" => new Vector3(0.316f, 0.45f, 0),
                    _ => h.localPosition,
                };
            }
            EditorUtility.SetDirty(jar);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtifactModelSetup] Thạp: đã đặt {jar.hotspots.Count} điểm chạm theo kích thước mô hình.");
        }

        /// <summary>Đặt vị trí điểm chạm của trống theo kích thước mô hình thật.</summary>
        static void PlaceDrumHotspots()
        {
            if (!ArtifactRegistry.TryGetById("dongson_drum_ngoclu", out var drum) || drum.modelPrefab == null) return;
            var b = new Bounds();
            bool first = true;
            foreach (var r in drum.modelPrefab.GetComponentsInChildren<MeshFilter>())
            {
                var mb = r.sharedMesh.bounds;
                if (first) { b = mb; first = false; } else b.Encapsulate(mb);
            }
            float top = b.max.y, faceR = b.extents.x / 1.033f; // tang trống rộng hơn mặt 3,3%
            foreach (var h in drum.hotspots)
            {
                h.localPosition = h.id switch
                {
                    "star" => new Vector3(0, top, 0),
                    "lac_birds" => new Vector3(faceR * 0.70f, top, 0),
                    "feather_people" => new Vector3(0, top, faceR * 0.46f),
                    _ => h.localPosition,
                };
            }
            EditorUtility.SetDirty(drum);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtifactModelSetup] Trống: cao {top:0.000} m, bán kính mặt {faceR:0.000} m, đã đặt {drum.hotspots.Count} điểm chạm.");
        }
    }
}
