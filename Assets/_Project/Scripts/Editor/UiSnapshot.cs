using System.Linq;
using System.IO;
using System.Reflection;
using MuseumCompanion.Core;
using MuseumCompanion.Game;
using MuseumCompanion.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.EditorTools
{
    /// <summary>
    /// Chụp ảnh giao diện trò chơi truy tìm và bộ sưu tập ra Docs/Screens (dùng cho báo cáo, Figma),
    /// không cần Play hay điện thoại: dựng giao diện trong Editor rồi render qua camera vào RenderTexture.
    /// </summary>
    public static class UiSnapshot
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const string Dir = "Docs/Screens";

        [MenuItem("Museum/Debug/Snapshot hunt + collection UI", priority = 42)]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            var core = new System.Collections.Generic.List<ArtifactData>(ArtifactRegistry.Core);
            ProgressManager.ResetAll();
            AgeModeManager.Set(AgeLevel.Student);

            var (cam, canvas) = Setup();
            try
            {
                var quiz = canvas.gameObject.AddComponent<QuizUI>();
                var ui = canvas.gameObject.AddComponent<HuntUI>();
                Call(quiz, "Awake"); Call(quiz, "OnEnable"); Call(ui, "Awake"); Call(ui, "OnEnable");
                var popup = Get<GameObject>(ui, "popup");
                void Primary() => Get<Button>(ui, "primary").onClick.Invoke();

                ui.SetActive(true);
                Shot(cam, canvas, "hunt_1_clue");
                Primary();
                Shot(cam, canvas, "hunt_2_wait");
                ExhibitEvents.RaiseFound(core[3]);
                Shot(cam, canvas, "hunt_3_wrong");
                Primary();
                ExhibitEvents.RaiseFound(core[0]);
                Shot(cam, canvas, "hunt_4_found");
                popup.SetActive(false);
                Shot(cam, canvas, "hunt_5_explore");
                quiz.Open(core[0]);
                Shot(cam, canvas, "hunt_6_quiz");
                quiz.Close(); ui.SetActive(false);

                // hướng dẫn nhanh ở lần đầu vào màn quét
                var guide = canvas.gameObject.AddComponent<GuideUI>();
                Call(guide, "Awake");
                guide.minPageSeconds = -1f;
                guide.Open();
                for (int i = 1; i <= 3; i++) { Shot(cam, canvas, "guide_" + i); if (i < 3) Get<Button>(guide, "next").onClick.Invoke(); }
                Call(ui, "OnDisable"); Call(quiz, "OnDisable");
            }
            finally { ExhibitEvents.ClearPause(); Object.DestroyImmediate(canvas.gameObject); }

            // Bộ sưu tập: giả lập đã xong khu A, có 1 huy hiệu khu
            foreach (var a in core) if (a.zone == MuseumZone.DongSon) { ProgressManager.Unlock(a); ProgressManager.AwardBadge(Badges.ArtifactPrefix + a.id); ProgressManager.RecordQuiz(a.id, 4, 4); }
            ProgressManager.AwardBadge(Badges.ZoneDongSon);
            var host = new GameObject("CollectionHost");
            try
            {
                var coll = host.AddComponent<CollectionUI>();
                typeof(CollectionUI).GetMethod("Start", F).Invoke(coll, null);
                var ccanvas = Object.FindAnyObjectByType<Canvas>();
                Shot(cam, ccanvas, "collection_badges");
                // Tuần 7: dòng thời gian (khu A đã tìm, thêm 2 hiện vật khu C)
                foreach (var a in ArtifactRegistry.InZone(MuseumZone.Sculpture).Take(2)) ProgressManager.Unlock(a);
                var bgPanel = ccanvas.transform.GetChild(0);
                TimelineUI.Open(bgPanel);
                Shot(cam, ccanvas, "timeline");
                Object.DestroyImmediate(ccanvas.gameObject);
            }
            finally { Object.DestroyImmediate(host); Object.DestroyImmediate(cam.gameObject); ProgressManager.ResetAll(); }
            Debug.Log($"[UiSnapshot] Đã lưu ảnh vào {Dir}");
        }

        static (Camera, Canvas) Setup()
        {
            var cam = new GameObject("SnapCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x6E, 0x7B, 0x84, 0xFF); // giả lập khung camera
            cam.orthographic = true;
            var canvas = UIFactory.CreateCanvas("SnapCanvas");
            return (cam, canvas);
        }

        static void Shot(Camera cam, Canvas canvas, string name)
        {
            const int w = 540, h = 960;
            UiTheme.Apply(canvas.transform); // cùng giao diện như trên điện thoại
            foreach (var m in canvas.GetComponentsInChildren<PopupMedallion>(true))
            {
                if (!m.transform.Find("Medal")) Call(m, "Start");
                Call(m, "Update");
            }
            var rt = new RenderTexture(w, h, 24);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1;
            cam.targetTexture = rt;
            var scaler = canvas.GetComponent<CanvasScaler>();
            var crt = (RectTransform)canvas.transform;
            // Trong Editor không có màn hình: ép kích thước canvas theo tỉ lệ 9:16
            cam.aspect = (float)w / h;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"{Dir}/{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
        }

        static void Call(object o, string m, params object[] args) =>
            o.GetType().GetMethod(m, F, null, System.Array.ConvertAll(args, a => a.GetType()), null).Invoke(o, args);
        static T Get<T>(object o, string f) => (T)o.GetType().GetField(f, F).GetValue(o);
    }
}
