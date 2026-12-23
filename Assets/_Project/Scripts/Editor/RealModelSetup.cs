using System.Collections.Generic;
using System.IO;
using MuseumCompanion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MuseumCompanion.EditorTools
{
    /// <summary>
    /// Nhập mô hình hiện vật do Nguyễn Minh Đức dựng (Art/Models/Real/&lt;id&gt;/, đã chuẩn hóa bằng
    /// Tools/ModelGen/prepare_real_models.py): texture, vật liệu Standard (màu + normal + metallic/smoothness),
    /// prefab gốc ở tâm đáy (kích thước thật, mặt trước quay về -Z), vùng chạm, ảnh nhỏ,
    /// rồi tính vị trí điểm chạm và ngọn lửa từ anchor trong artifacts.json.
    /// </summary>
    public static class RealModelSetup
    {
        const string Dir = "Assets/_Project/Art/Models/Real";
        const string MatDir = "Assets/_Project/Art/Materials/Real";
        const string ThumbDir = "Assets/_Project/Art/Thumbnails";
        const string PrefabDir = "Assets/_Project/Prefabs";
        const string PreviewDir = "Docs/Previews/Real";

        /// <summary>Góc xoay quanh trục đứng để mặt trước của hiện vật quay về phía người xem (-Z).</summary>
        static readonly Dictionary<string, float> Yaw = new Dictionary<string, float>
        {
            ["ceramic_tran_brown_vase"] = 180f,   // mặt có hình chiến binh
            ["dongson_lamp_kneeling"] = 180f,
            ["dongson_piggyback"] = 180f,
            ["sculpture_lion_batam"] = 180f,
            ["sculpture_tiger_tranthudo"] = 30f,  // đầu hổ hướng chéo về phía người xem
        };

        /// <summary>Chạy cả chuỗi tuần 7 (batch): nạp nội dung, nhập mô hình, đặt điểm chạm, ảnh kiểm tra.</summary>
        public static void Week7()
        {
            AssetDatabase.Refresh();
            ProjectSetup.ConfigureTargetTextures();
            ContentImporter.Import();
            Run();
            FrontPreviews();
            ContentImporter.Validate();
        }

        [MenuItem("Museum/Art/Setup real models", priority = 29)]
        public static void Run()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            int n = 0;
            foreach (var d in Directory.GetDirectories(Dir))
            {
                if (Setup(Path.GetFileName(d))) n++;
            }
            AssetDatabase.SaveAssets();
            Thumbnails();
            PlaceAnchors();
            AssetDatabase.SaveAssets();
            Debug.Log($"[RealModelSetup] Đã xử lý {n} mô hình.");
        }

        static void Tex(string path, bool normal, bool linear, int max)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !linear && !normal;
            ti.maxTextureSize = max;
            ti.mipmapEnabled = true;
            ti.alphaIsTransparency = false;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }

        static bool Setup(string id)
        {
            string d = $"{Dir}/{id}";
            string fbx = $"{d}/{id}.fbx";
            if (!File.Exists(fbx)) return false;
            string alb = $"{d}/{id}_albedo.jpg", nrm = $"{d}/{id}_normal.png", ms = $"{d}/{id}_ms.png";
            AssetDatabase.ImportAsset(alb); AssetDatabase.ImportAsset(nrm); AssetDatabase.ImportAsset(ms);
            Tex(alb, false, false, 2048);
            Tex(nrm, true, true, 1024);
            Tex(ms, false, true, 1024);

            string matPath = $"{MatDir}/{id}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Standard")) { name = id }; AssetDatabase.CreateAsset(mat, matPath); }
            mat.color = Color.white;
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(alb);
            var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(nrm);
            if (nt) { mat.SetTexture("_BumpMap", nt); mat.EnableKeyword("_NORMALMAP"); }
            var mt = AssetDatabase.LoadAssetAtPath<Texture2D>(ms);
            if (mt)
            {
                mat.SetTexture("_MetallicGlossMap", mt); mat.EnableKeyword("_METALLICGLOSSMAP");
                mat.SetFloat("_GlossMapScale", 0.85f);
            }
            else { mat.SetFloat("_Metallic", 0.3f); mat.SetFloat("_Glossiness", 0.4f); }
            EditorUtility.SetDirty(mat);

            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
            mi.isReadable = false; mi.globalScale = 1f; mi.useFileScale = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            var slots = new HashSet<string> { id };
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is Renderer r) foreach (var m in r.sharedMaterials) if (m) slots.Add(m.name);
            foreach (var s in slots) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), s), mat);
            mi.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var root = new GameObject(id);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.name = "Model";
            inst.transform.SetParent(root.transform, false);
            inst.transform.localRotation = Quaternion.Euler(0, Yaw.TryGetValue(id, out var y) ? y : 0f, 0);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            var b = Bounds(root);
            var box = root.AddComponent<BoxCollider>();   // vùng chạm cho tương tác "chạm để nghe / thắp đèn"
            box.center = b.center; box.size = b.size;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{id}.prefab");
            Object.DestroyImmediate(root);

            if (ArtifactRegistry.TryGetById(id, out var a))
            {
                a.modelPrefab = prefab;
                EditorUtility.SetDirty(a);
            }
            Debug.Log($"[RealModelSetup] {id}: {b.size.x:0.000} × {b.size.y:0.000} × {b.size.z:0.000} m");
            return true;
        }

        static Bounds Bounds(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------------- ảnh nhỏ cho bộ sưu tập, dòng thời gian ----------------
        static void Thumbnails()
        {
            Directory.CreateDirectory(ThumbDir);
            foreach (var a in ArtifactRegistry.All)
            {
                if (a.modelPrefab == null) continue;
                string path = $"{ThumbDir}/{a.id}.png";
                if (!File.Exists(path)) Render(a.modelPrefab, path, 512, 20f, true);
                AssetDatabase.ImportAsset(path);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.maxTextureSize != 256)
                {
                    ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true;
                    ti.maxTextureSize = 256; ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                }
                a.thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                EditorUtility.SetDirty(a);
            }
        }

        /// <summary>Ảnh mô hình nền trong suốt cho thẻ in (tuần 8: cả 15 thẻ dùng ảnh mô hình):
        /// References/&lt;targetName&gt;/model_&lt;id&gt;.png, 1600 px. Ảnh nhỏ bộ sưu tập cũng vẽ lại theo mô hình hiện tại.</summary>
        public static void CardRenders()
        {
            foreach (var a in ArtifactRegistry.All)
            {
                if (a.modelPrefab == null) continue;
                string dir = $"References/{a.targetName}";
                Directory.CreateDirectory(dir);
                Render(a.modelPrefab, $"{dir}/model_{a.id}.png", 1600, 20f, true);
                string thumb = $"{ThumbDir}/{a.id}.png";
                if (File.Exists(thumb)) AssetDatabase.DeleteAsset(thumb);
            }
            Thumbnails();
            AssetDatabase.SaveAssets();
            Debug.Log("[RealModelSetup] Đã vẽ ảnh mô hình cho thẻ và ảnh nhỏ.");
        }

        /// <summary>Ảnh nhìn từ phía người xem (-Z) để kiểm tra hướng mặt trước: Docs/Previews/Real/&lt;id&gt;.png.</summary>
        [MenuItem("Museum/Art/Render front previews", priority = 32)]
        public static void FrontPreviews()
        {
            Directory.CreateDirectory(PreviewDir);
            foreach (var d in Directory.GetDirectories(Dir))
            {
                string id = Path.GetFileName(d);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{id}.prefab");
                ArtifactRegistry.TryGetById(id, out var a);
                if (prefab) Render(prefab, $"{PreviewDir}/{id}.png", 512, 20f, false, a);
            }
            Debug.Log($"[RealModelSetup] Ảnh mặt trước: {PreviewDir}");
        }

        static void Render(GameObject prefab, string path, int size, float elevation, bool transparent, ArtifactData withHotspots = null)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var b = Bounds(inst);
            if (withHotspots != null)
            {
                foreach (var h in withHotspots.hotspots) Marker(scene, inst.transform.TransformPoint(h.localPosition), b.size.magnitude * 0.03f, new Color(1f, 0.8f, 0.2f));
                foreach (var p in withHotspots.lightPoints) Marker(scene, inst.transform.TransformPoint(p), b.size.magnitude * 0.02f, new Color(1f, 0.4f, 0.1f));
            }
            void L(Quaternion rot, float i)
            {
                var go = new GameObject("L"); EditorSceneManager.MoveGameObjectToScene(go, scene);
                var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; go.transform.rotation = rot;
            }
            L(Quaternion.Euler(45, -35, 0), 1.25f);
            L(Quaternion.Euler(20, 150, 0), 0.55f);
            var camGo = new GameObject("Cam"); EditorSceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = scene; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = transparent ? new Color(0, 0, 0, 0) : new Color(0.93f, 0.91f, 0.86f, 1);
            cam.fieldOfView = 30;
            float dist = b.extents.magnitude / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.02f;
            camGo.transform.rotation = Quaternion.Euler(elevation, -25, 0);
            camGo.transform.position = b.center - camGo.transform.forward * dist;
            cam.nearClipPlane = dist * 0.01f; cam.farClipPlane = dist * 3;
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release();
            EditorSceneManager.ClosePreviewScene(scene);
        }

        static void Marker(UnityEngine.SceneManagement.Scene scene, Vector3 p, float d, Color c)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(s.GetComponent<Collider>());
            EditorSceneManager.MoveGameObjectToScene(s, scene);
            s.transform.position = p; s.transform.localScale = Vector3.one * d;
            var m = new Material(Shader.Find("Unlit/Color")) { color = c };
            s.GetComponent<Renderer>().sharedMaterial = m;
        }

        // ---------------- anchor → vị trí trên bề mặt ----------------
        static readonly Vector3 Far = new Vector3(5000, 5000, 5000);

        /// <summary>Bắn tia lên bề mặt mô hình theo anchor của điểm chạm và ngọn lửa.</summary>
        [MenuItem("Museum/Art/Place anchored hotspots", priority = 33)]
        public static void PlaceAnchors()
        {
            foreach (var a in ArtifactRegistry.All)
            {
                bool any = a.lightAnchors.Count > 0;
                foreach (var h in a.hotspots) any |= h.HasAnchor;
                if (!any || a.modelPrefab == null) continue;

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(a.modelPrefab);
                inst.transform.position = Far;
                foreach (var c in inst.GetComponentsInChildren<Collider>()) c.enabled = false;
                var cols = new List<MeshCollider>();
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc);
                }
                Physics.SyncTransforms();
                var b = Bounds(inst);
                foreach (var h in a.hotspots)
                    if (h.HasAnchor) h.localPosition = inst.transform.InverseTransformPoint(Cast(b, h.anchor, false, cols));
                a.lightPoints = new List<Vector3>();
                foreach (var l in a.lightAnchors)
                    a.lightPoints.Add(inst.transform.InverseTransformPoint(Cast(b, l, true, cols)));
                Object.DestroyImmediate(inst);
                EditorUtility.SetDirty(a);
                Debug.Log($"[RealModelSetup] {a.id}: đặt {a.hotspots.Count} điểm chạm, {a.lightPoints.Count} ngọn lửa.");
            }
        }

        static Vector3 Cast(Bounds b, Vector3 an, bool down, List<MeshCollider> cols)
        {
            var target = new Vector3(b.center.x + an.x * b.extents.x, b.min.y + an.y * b.size.y, b.center.z + an.z * b.extents.z);
            float L = b.size.magnitude * 2f;
            Vector3 dir;
            if (down || an.y >= 0.999f) dir = Vector3.down;
            else
            {
                var n = new Vector3(an.x, 0, an.z);
                dir = -(n.sqrMagnitude < 1e-4f ? Vector3.back : n.normalized);
            }
            var ray = new Ray(target - dir * L, dir);
            float best = float.MaxValue; Vector3 hitP = target;
            foreach (var c in cols)
                if (c.Raycast(ray, out var hit, L * 2f) && hit.distance < best) { best = hit.distance; hitP = hit.point; }
            return hitP;
        }
    }
}
