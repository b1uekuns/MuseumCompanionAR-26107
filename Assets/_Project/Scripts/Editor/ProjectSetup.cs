using System.Collections.Generic;
using System.IO;
using System.Linq;
using MuseumCompanion.Core;
using MuseumCompanion.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MuseumCompanion.EditorTools
{
    /// <summary>Thiết lập project: Player Settings cho Android, tạo các scene cơ bản.</summary>
    public static class ProjectSetup
    {
        const string SceneDir = "Assets/_Project/Scenes";
        public const string PackageName = "com.nhom26107.museumcompanion";

        [MenuItem("Museum/Setup/Apply Android player settings", priority = 20)]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Nhom26107";
            PlayerSettings.productName = "Museum Companion";
            PlayerSettings.bundleVersion = "0.1.0";

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, PackageName);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; // Android 10+ (yêu cầu của Vuforia 11.4)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            var ios = NamedBuildTarget.iOS;
            PlayerSettings.SetApplicationIdentifier(ios, PackageName);
            PlayerSettings.iOS.cameraUsageDescription = "Ứng dụng dùng camera để nhận diện thẻ hiện vật.";

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Đã áp dụng Player Settings (IL2CPP, ARM64, Android 10+, Portrait).");
        }

        [MenuItem("Museum/Setup/Create base scenes", priority = 21)]
        public static void CreateScenes()
        {
            Directory.CreateDirectory(SceneDir);
            CreateMainMenu();
            CreateEmptyScene(SceneFlow.ARScan, "Nam: thêm Vuforia ARCamera và các ImageTarget vào scene này");
            CreateEmptyScene(SceneFlow.Collection, "Nam: bộ sưu tập và huy hiệu (tuần 3)");

            EditorBuildSettings.scenes = new[] { SceneFlow.MainMenu, SceneFlow.ARScan, SceneFlow.Collection }
                .Select(n => new EditorBuildSettingsScene($"{SceneDir}/{n}.unity", true)).ToArray();
            Debug.Log("[ProjectSetup] Đã tạo 3 scene và thêm vào Build Settings.");
        }

        /// <summary>Chạy toàn bộ bước setup (dùng cho batchmode: -executeMethod MuseumCompanion.EditorTools.ProjectSetup.RunAll).</summary>
        public static void RunAll()
        {
            ApplyPlayerSettings();
            ContentImporter.Import();
            CreateScenes();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Tuần 2: cấu hình ảnh thẻ, mô hình, giao diện ARScan rồi chạy test (batchmode).</summary>
        public static void RunWeek2()
        {
            ContentImporter.Import();
            ConfigureTargetTextures();
            ArtifactModelSetup.SetupAll();
            BuildARScanUI();
            CoreSmokeTest.Run();
        }

        /// <summary>Tuần 3: mô hình mới, điểm chạm, câu đố, bộ sưu tập, thuyết minh rồi chạy test (batchmode).</summary>
        public static void RunWeek3()
        {
            ContentImporter.Import();
            ArtifactModelSetup.SetupAll();
            ContentImporter.AssignNarration();
            BuildARScanUI();
            AddMainMenuCollectionButton();
            BuildCollectionScene();
            CoreSmokeTest.Run();
        }

        /// <summary>Tuần 4: đủ 8 mô hình (mũi giáo, ấm Bát Tràng, bình hoa nâu), ảnh xem trước rồi chạy test (batchmode).</summary>
        public static void RunWeek4()
        {
            AssetDatabase.Refresh();
            ContentImporter.Import();
            ArtifactModelSetup.SetupAll();
            PreviewRenderer.RenderAll();
            CoreSmokeTest.Run();
        }

        /// <summary>Tuần 5: gán thuyết minh, giao diện trò chơi truy tìm và huy hiệu rồi chạy test (batchmode).</summary>
        public static void RunWeek5()
        {
            AssetDatabase.Refresh();
            ContentImporter.Import();
            ArtifactModelSetup.SetupAll();
            ContentImporter.AssignNarration();
            BuildARScanUI();
            CoreSmokeTest.Run();
        }

        // ---------------- MainMenu, Collection (tuần 3) ----------------
        [MenuItem("Museum/Setup/Add collection button to MainMenu", priority = 24)]
        public static void AddMainMenuCollectionButton()
        {
            var scene = EditorSceneManager.OpenScene($"{SceneDir}/{SceneFlow.MainMenu}.unity", OpenSceneMode.Single);
            var panel = Object.FindFirstObjectByType<AgeSelectUI>()?.transform.Find("Panel");
            if (panel == null) { Debug.LogError("[ProjectSetup] Không thấy Panel trong MainMenu"); return; }
            var old = panel.Find("CollectionButton");
            if (old) Object.DestroyImmediate(old.gameObject);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var btn = AddButton(panel, "CollectionButton", "Bộ sưu tập của tôi", font);
            btn.image.color = new Color32(0x55, 0x4C, 0x45, 0xFF);
            btn.gameObject.AddComponent<SceneButton>().target = SceneButton.Target.Collection;
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ProjectSetup] MainMenu: đã thêm nút Bộ sưu tập.");
        }

        [MenuItem("Museum/Setup/Build Collection scene", priority = 25)]
        public static void BuildCollectionScene()
        {
            var scene = EditorSceneManager.OpenScene($"{SceneDir}/{SceneFlow.Collection}.unity", OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name.StartsWith("__NOTE__") || go.name == "EventSystem" || go.name == "Collection") Object.DestroyImmediate(go);
            var cam = Object.FindFirstObjectByType<Camera>();
            if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x2B, 0x1E, 0x16, 0xFF); }
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            new GameObject("Collection", typeof(CollectionUI));
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ProjectSetup] Đã dựng scene Collection.");
        }

        // ---------------- thẻ target ----------------
        [MenuItem("Museum/Cards/Configure target textures", priority = 25)]
        public static void ConfigureTargetTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Resources/Targets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                // Vuforia tạo target lúc chạy từ Texture2D: cần đọc được pixel, không nén, không mipmap
                ti.isReadable = true;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            Debug.Log("[ProjectSetup] Đã cấu hình ảnh thẻ trong Resources/Targets.");
        }

        // ---------------- ARScan ----------------
        [MenuItem("Museum/Setup/Build ARScan UI", priority = 22)]
        public static void BuildARScanUI()
        {
            string path = $"{SceneDir}/{SceneFlow.ARScan}.unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name.StartsWith("__NOTE__") || go.name == "UI" || go.name == "EventSystem" || go.name == "ScanSimulator" || go.name == "DiscoveryRecorder")
                    Object.DestroyImmediate(go);

            new GameObject("__NOTE__ ARCamera + targets: menu Museum > Setup > Install Vuforia scene (sau khi import Vuforia)");
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            new GameObject("ScanSimulator", typeof(ScanSimulator));
            new GameObject("DiscoveryRecorder", typeof(MuseumCompanion.Game.DiscoveryRecorder)); // quét được = đã khám phá (bộ sưu tập)

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(AudioSource));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            // Panel nửa dưới
            var panel = NewUI("InfoPanel", canvasGo.transform);
            panel.anchorMin = new Vector2(0, 0); panel.anchorMax = new Vector2(1, 0.42f);
            panel.offsetMin = Vector2.zero; panel.offsetMax = Vector2.zero;
            panel.gameObject.AddComponent<Image>().color = new Color32(0x2B, 0x1E, 0x16, 0xE6);
            var title = AddText(panel, "Title", "Tên hiện vật", font, 60, FontStyle.Bold, 90, new Color32(0xF2, 0xC9, 0x4C, 0xFF));
            Place(title.rectTransform, 0.04f, 0.83f, 0.96f, 0.97f);
            var period = AddText(panel, "Period", "Niên đại", font, 38, FontStyle.Italic, 60, Color.white);
            Place(period.rectTransform, 0.04f, 0.74f, 0.96f, 0.83f);
            var body = AddText(panel, "Body", "Nội dung", font, 38, FontStyle.Normal, 300, Color.white);
            body.alignment = TextAnchor.UpperLeft;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            Place(body.rectTransform, 0.05f, 0.20f, 0.95f, 0.72f);
            var narr = AddButton(panel, "NarrationButton", "Thuyết minh", font);
            Place((RectTransform)narr.transform, 0.04f, 0.04f, 0.34f, 0.16f);
            var quizBtn = AddButton(panel, "QuizButton", "Câu đố", font);
            Place((RectTransform)quizBtn.transform, 0.36f, 0.04f, 0.64f, 0.16f);
            var age = AddButton(panel, "ChangeAgeButton", "Đổi tuổi", font);
            Place((RectTransform)age.transform, 0.66f, 0.04f, 0.96f, 0.16f);

            // Gợi ý quét ở trên cùng
            var hint = AddText(canvasGo.transform, "ScanHint", "Hướng camera vào thẻ hiện vật", font, 40, FontStyle.Bold, 100, Color.white);
            Place(hint.rectTransform, 0.05f, 0.90f, 0.585f, 0.97f); // chừa chỗ cho nút "?" của GuideUI
            var coll = AddButton(canvasGo.transform, "CollectionButton", "Bộ sưu tập", font);
            Place((RectTransform)coll.transform, 0.72f, 0.905f, 0.97f, 0.965f);
            coll.GetComponentInChildren<Text>().fontSize = 38;
            coll.gameObject.AddComponent<SceneButton>().target = SceneButton.Target.Collection;

            var info = canvasGo.AddComponent<InfoPanelUI>();
            var so = new SerializedObject(info);
            so.FindProperty("panel").objectReferenceValue = panel.gameObject;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("periodText").objectReferenceValue = period;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("changeAgeButton").objectReferenceValue = age;
            so.FindProperty("narrationButton").objectReferenceValue = narr;
            so.FindProperty("audioSource").objectReferenceValue = canvasGo.GetComponent<AudioSource>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // Tuần 3: thẻ điểm chạm, câu đố (tự dựng giao diện lúc chạy)
            canvasGo.AddComponent<HotspotCardUI>();
            var quiz = canvasGo.AddComponent<QuizUI>();
            var qso = new SerializedObject(quiz);
            qso.FindProperty("openButton").objectReferenceValue = quizBtn;
            qso.ApplyModifiedPropertiesWithoutUndo();

            // Tuần 5: trò chơi truy tìm (nút "Truy tìm", thẻ gợi ý, huy hiệu)
            canvasGo.AddComponent<HuntUI>();
            canvasGo.AddComponent<FpsCounter>(); // đo hiệu năng trên điện thoại
            canvasGo.AddComponent<GuideUI>();    // hướng dẫn nhanh lần đầu, nút "?"

            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ProjectSetup] Đã dựng giao diện ARScan (InfoPanel, câu đố, điểm chạm, ScanSimulator).");
        }

        static void Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        // ---------------- Vuforia ----------------
        [MenuItem("Museum/Setup/Install Vuforia scene", priority = 23)]
        public static void InstallVuforiaScene()
        {
            if (System.AppDomain.CurrentDomain.GetAssemblies().All(a => a.GetType("Vuforia.VuforiaBehaviour") == null))
            {
                Debug.LogError("[ProjectSetup] Chưa có Vuforia. Import package Vuforia trước (README mục 2).");
                return;
            }
            string arDir = "Assets/_Project/Scripts/AR";
            Directory.CreateDirectory(arDir);
            foreach (var f in new[] { "ExhibitTarget", "RuntimeTargetLoader" })
            {
                string dst = $"{arDir}/{f}.cs";
                if (!File.Exists(dst)) File.Copy($"Tools/Pending/{f}.cs.txt", dst);
            }
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene($"{SceneDir}/{SceneFlow.ARScan}.unity", OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.GetComponent<Camera>() != null || go.name.StartsWith("__NOTE__")) Object.DestroyImmediate(go);
            EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/AR Camera");
            var loaderType = System.Type.GetType("MuseumCompanion.AR.RuntimeTargetLoader, Assembly-CSharp");
            if (loaderType == null)
            {
                EditorSceneManager.SaveScene(scene);
                Debug.LogWarning("[ProjectSetup] Đã chép script AR. Chờ Unity biên dịch xong rồi chạy lại lệnh này một lần nữa để thêm TargetLoader.");
                return;
            }
            new GameObject("TargetLoader").AddComponent(loaderType);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ProjectSetup] Đã thêm AR Camera và TargetLoader. Nhớ dán license key trong Vuforia Engine Configuration.");
        }

        // ---------------- scenes ----------------
        static void CreateEmptyScene(string name, string note)
        {
            string path = $"{SceneDir}/{name}.unity";
            if (File.Exists(path)) { Debug.Log($"Bỏ qua {path} (đã có)"); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject($"__NOTE__ {note}");
            EditorSceneManager.SaveScene(scene, path);
        }

        static void CreateMainMenu()
        {
            string path = $"{SceneDir}/{SceneFlow.MainMenu}.unity";
            if (File.Exists(path)) { Debug.Log($"Bỏ qua {path} (đã có)"); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = new Color32(0x2B, 0x1E, 0x16, 0xFF); // nâu đồng

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var panel = NewUI("Panel", canvasGo.transform);
            Stretch(panel);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 40;
            layout.padding = new RectOffset(80, 80, 200, 200);
            layout.childControlWidth = true; layout.childControlHeight = false;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

            AddText(panel, "Title", "BẢO TÀNG CỔ VẬT VIỆT NAM", font, 64, FontStyle.Bold, 180, new Color32(0xF2, 0xC9, 0x4C, 0xFF));
            AddText(panel, "Subtitle", "Khu Đông Sơn · Khu Gốm sứ · Khu Điêu khắc", font, 40, FontStyle.Normal, 80, Color.white).resizeTextForBestFit = true;
            var current = AddText(panel, "CurrentAge", "Bạn thuộc nhóm tuổi nào?", font, 40, FontStyle.Italic, 120, new Color(1, 1, 1, 0.8f));

            var child = AddButton(panel, "ChildButton", AgeModeManager.DisplayName(AgeLevel.Child), font);
            var student = AddButton(panel, "StudentButton", AgeModeManager.DisplayName(AgeLevel.Student), font);
            var adult = AddButton(panel, "AdultButton", AgeModeManager.DisplayName(AgeLevel.Adult), font);

            var ui = canvasGo.AddComponent<AgeSelectUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("childButton").objectReferenceValue = child;
            so.FindProperty("studentButton").objectReferenceValue = student;
            so.FindProperty("adultButton").objectReferenceValue = adult;
            so.FindProperty("currentLabel").objectReferenceValue = current;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, path);
        }

        static RectTransform NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static Text AddText(Transform parent, string name, string text, Font font, int size, FontStyle style, float height, Color color)
        {
            var rt = NewUI(name, parent);
            rt.sizeDelta = new Vector2(0, height);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        static Button AddButton(Transform parent, string name, string label, Font font)
        {
            var rt = NewUI(name, parent);
            rt.sizeDelta = new Vector2(0, 160);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color32(0x8C, 0x5A, 0x2B, 0xFF);
            var btn = rt.gameObject.AddComponent<Button>();
            var txt = AddText(rt, "Label", label, font, 48, FontStyle.Bold, 160, Color.white);
            Stretch((RectTransform)txt.transform);
            return btn;
        }
    }
}
