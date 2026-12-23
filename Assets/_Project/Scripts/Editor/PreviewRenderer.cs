using System.IO;
using MuseumCompanion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MuseumCompanion.EditorTools
{
    /// <summary>Render ảnh xem trước các prefab hiện vật (dùng cho báo cáo, thumbnail bộ sưu tập).</summary>
    public static class PreviewRenderer
    {
        const string OutDir = "Docs/Previews";

        [MenuItem("Museum/Art/Render previews", priority = 31)]
        public static void RenderAll()
        {
            Directory.CreateDirectory(OutDir);
            foreach (var a in ArtifactRegistry.All)
                if (a.modelPrefab) Render(a.modelPrefab, $"{OutDir}/{a.id}.png", 25f);
            var ex = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/_example_bowl.prefab");
            if (ex) Render(ex, $"{OutDir}/_example_bowl.png", 25f);
            // ảnh nhìn từ trên: mặt trống, nắp thạp, lòng bát
            foreach (var id in new[] { "dongson_drum_ngoclu", "dongson_jar_daothinh", "ceramic_ly_celadon_bowl", "ceramic_battrang_teapot" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{id}.prefab");
                if (go) Render(go, $"{OutDir}/{id}_top.png", 70f);
            }
            Debug.Log($"[PreviewRenderer] Đã lưu ảnh vào {OutDir}");
        }

        static void Render(GameObject prefab, string path, float elevation)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var b = new Bounds(inst.transform.position, Vector3.zero);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);

            var lightGo = new GameObject("Key");
            SceneManager_Move(lightGo, scene);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.3f;
            lightGo.transform.rotation = Quaternion.Euler(45, -35, 0);
            var fillGo = new GameObject("Fill");
            SceneManager_Move(fillGo, scene);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = 0.5f;
            fillGo.transform.rotation = Quaternion.Euler(20, 150, 0);

            var camGo = new GameObject("Cam");
            SceneManager_Move(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = scene;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.93f, 0.91f, 0.86f);
            cam.fieldOfView = 30;
            float dist = b.extents.magnitude / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            camGo.transform.rotation = Quaternion.Euler(elevation, -30, 0);
            camGo.transform.position = b.center - camGo.transform.forward * dist;
            cam.nearClipPlane = 0.01f; cam.farClipPlane = dist * 3;

            var rt = new RenderTexture(1024, 1024, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            EditorSceneManager.ClosePreviewScene(scene);
        }

        static void SceneManager_Move(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    }
}
