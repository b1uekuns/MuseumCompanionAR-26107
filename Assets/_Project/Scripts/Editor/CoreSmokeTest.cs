using System.Linq;
using MuseumCompanion.Core;
using MuseumCompanion.Game;
using UnityEditor;
using UnityEngine;

namespace MuseumCompanion.EditorTools
{
    /// <summary>Kiểm tra nhanh các lớp lõi mà không cần điện thoại hay Vuforia.</summary>
    public static class CoreSmokeTest
    {
        [MenuItem("Museum/Debug/Run core smoke test", priority = 40)]
        public static void Run()
        {
            int fail = 0;
            void Check(bool ok, string what) { if (!ok) fail++; Debug.Log($"[SmokeTest] {(ok ? "PASS" : "FAIL")} {what}"); }

            Check(ArtifactRegistry.All.Count == 15, $"Registry có 15 hiện vật (thực tế {ArtifactRegistry.All.Count})");
            Check(ArtifactRegistry.TryGetByTarget("A01_TrongDongNgocLu", out var drum), "Tìm trống đồng theo targetName");
            Check(ArtifactRegistry.TryGetByTarget("a01_trongdongngoclu", out _), "targetName không phân biệt hoa thường");
            Check(!ArtifactRegistry.TryGetByTarget("KhongTonTai", out _), "Target lạ trả về false");
            Check(ArtifactRegistry.NextAfter(drum)?.id == "dongson_jar_daothinh", "Hiện vật kế tiếp sau trống là thạp");

            var prevAge = AgeModeManager.Current;
            AgeLevel? evt = null;
            void OnChanged(AgeLevel l) => evt = l;
            AgeModeManager.Changed += OnChanged;
            AgeModeManager.Set(AgeLevel.Child);
            Check(AgeModeManager.Current == AgeLevel.Child && evt == AgeLevel.Child, "Đổi tuổi và phát sự kiện Changed");
            AgeModeManager.Changed -= OnChanged;
            AgeModeManager.Set(prevAge);

            Check(drum.GetQuiz(AgeLevel.Child).Count == 3, "Quiz trống cho Child = 3 câu");
            Check(drum.GetQuiz(AgeLevel.Student).Count == 4, "Quiz trống cho Student = 4 câu");
            Check(drum.GetQuiz(AgeLevel.Adult).Count == 5, "Quiz trống cho Adult = 5 câu");
            Check(drum.GetDescription(AgeLevel.Child) != drum.GetDescription(AgeLevel.Adult), "Nội dung khác nhau theo tuổi");

            const string jarId = "dongson_jar_daothinh";
            ProgressManager.ResetAll();
            Check(ProgressManager.Unlock(drum) && !ProgressManager.Unlock(drum), "Mở khóa lần đầu true, lần hai false");
            ProgressManager.RecordQuiz(drum.id, 2, 3);
            ProgressManager.RecordQuiz(drum.id, 3, 3);
            ProgressManager.RecordQuiz(jarId, 3, 4);
            ProgressManager.RecordQuiz(jarId, 3, 3);
            Check(ProgressManager.BestQuiz(drum.id).correct == 3 && ProgressManager.BestQuiz(jarId).total == 3,
                  "BestQuiz lấy kết quả cao nhất, so theo tỉ lệ (3/3 tốt hơn 3/4 khi đổi độ tuổi)");
            ProgressManager.Load(); // đọc lại từ file
            Check(ProgressManager.IsUnlocked(drum.id), "Tiến độ được lưu và đọc lại từ file");
            ProgressManager.ResetAll();
            Check(ProgressManager.UnlockedCount == 0, "ResetAll xóa tiến độ");

            // ---------- Tuần 3 ----------
            var core = ArtifactRegistry.Core.ToList();
            Check(core.Count == 8, "Có 8 hiện vật bắt buộc");
            Check(core.All(a => !a.GetDescription(AgeLevel.Child).Contains("TODO") && !a.GetDescription(AgeLevel.Adult).Contains("TODO")),
                  "8 hiện vật bắt buộc đã có nội dung 3 độ tuổi");
            Check(core.All(a => a.GetQuiz(AgeLevel.Child).Count >= 2 && a.GetQuiz(AgeLevel.Student).Count >= 2 && a.GetQuiz(AgeLevel.Adult).Count >= 2),
                  "Mỗi hiện vật bắt buộc có ít nhất 2 câu đố cho mỗi độ tuổi");
            Check(core.All(a => a.hotspots.Count >= 2), "Mỗi hiện vật bắt buộc có ít nhất 2 điểm chạm");
            foreach (var a in ArtifactRegistry.All)
            {
                Check(a.modelPrefab != null, $"Đã gán mô hình {a.id}");
                if (a.modelPrefab == null) continue;
                // Mô hình đặt trên thẻ: gốc ở tâm đáy, kích thước thật (5 cm – 1,2 m), điểm chạm nằm trong khối mô hình
                var b = new Bounds(); bool first = true;
                foreach (var mf in a.modelPrefab.GetComponentsInChildren<MeshFilter>())
                {
                    var mb = mf.sharedMesh.bounds;
                    if (first) { b = mb; first = false; } else b.Encapsulate(mb);
                }
                float hgt = b.size.y;
                Check(Mathf.Abs(b.min.y) < 0.005f && hgt > 0.005f && hgt < 1.5f, $"{a.id}: đáy ở mặt thẻ, cao {hgt * 100:0.0} cm");
                // khoảng cách từ mỗi điểm chạm tới bề mặt lưới (tam giác gần nhất, tọa độ theo gốc prefab)
                var root = a.modelPrefab.transform;
                float worst = 0f;
                foreach (var h in a.hotspots)
                {
                    float best = float.MaxValue;
                    foreach (var mf in a.modelPrefab.GetComponentsInChildren<MeshFilter>())
                    {
                        var toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                        var vs = mf.sharedMesh.vertices; var tris = mf.sharedMesh.triangles;
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            var q = ClosestOnTriangle(h.localPosition, toRoot.MultiplyPoint3x4(vs[tris[t]]),
                                                      toRoot.MultiplyPoint3x4(vs[tris[t + 1]]), toRoot.MultiplyPoint3x4(vs[tris[t + 2]]));
                            best = Mathf.Min(best, (q - h.localPosition).sqrMagnitude);
                        }
                    }
                    worst = Mathf.Max(worst, Mathf.Sqrt(best));
                }
                Check(worst < 0.03f, $"{a.id}: {a.hotspots.Count} điểm chạm cách bề mặt tối đa {worst * 100:0.0} cm");
            }

            Check(HuntStateMachine.Passed(2, 3) && !HuntStateMachine.Passed(1, 3) && HuntStateMachine.Passed(2, 4), "Ngưỡng qua câu đố = một nửa");
            ProgressManager.ResetAll();
            var hunt = new HuntStateMachine();
            hunt.Start();
            Check(hunt.State == HuntState.ShowClue && hunt.Target == core[0], "Hunt: bắt đầu ở gợi ý hiện vật 1");
            hunt.AcknowledgeClue();
            hunt.OnScanned(core[1]);
            Check(hunt.State == HuntState.WrongTarget, "Hunt: quét nhầm → WrongTarget");
            hunt.OnScanned(core[0]);
            Check(hunt.State == HuntState.WrongTarget && !ProgressManager.IsUnlocked(core[0].id), "Hunt: đang báo sai thì chưa quét, kể cả thẻ đúng");
            hunt.CloseWrongTarget();
            hunt.OnScanned(core[0]);
            Check(hunt.State == HuntState.Reward && ProgressManager.IsUnlocked(core[0].id) && ProgressManager.HuntStep == 1
                  && ProgressManager.HasBadge($"artifact_{core[0].id}") && ProgressManager.Data.quizResults.Count == 0,
                  "Hunt: quét đúng → mở khóa, huy hiệu, lưu bước, không cần câu đố");
            hunt.Continue();
            hunt.AcknowledgeClue(); hunt.OnScanned(core[0]);
            Check(hunt.State == HuntState.WrongTarget && hunt.LastAlreadyFound, "Hunt: quét lại thẻ đã tìm thấy → báo chưa đúng");
            hunt.CloseWrongTarget();
            for (int i = 1; i < core.Count; i++)
            {
                hunt.AcknowledgeClue(); hunt.OnScanned(hunt.Target);
                if (i == core.Count - 1)
                {
                    var reopened = new HuntStateMachine();
                    reopened.Start();
                    Check(reopened.State == HuntState.Completed && ProgressManager.HuntCompleted, "Hunt: thoát app sau hiện vật cuối → mở lại vẫn hoàn thành");
                }
                hunt.Continue();
            }
            Check(hunt.State == HuntState.Completed && ProgressManager.HuntCompleted, "Hunt: đi hết 8 hiện vật → Completed");
            Check(ProgressManager.HasBadge("zone_dongson") && ProgressManager.HasBadge("zone_ceramics") && !ProgressManager.HasBadge("perfect_scholar"),
                  "Hunt: huy hiệu 2 khu; chưa làm câu đố thì chưa có perfect_scholar");
            foreach (var c in core) { ProgressManager.RecordQuiz(c.id, 3, 3); Badges.OnFreeQuiz(c, 3, 3); }
            Check(ProgressManager.HasBadge("perfect_scholar"), "Đúng hết câu đố tự chọn của 8 hiện vật → perfect_scholar");
            var resumed = new HuntStateMachine();
            resumed.Start();
            Check(resumed.State == HuntState.Completed, "Hunt: mở lại sau khi xong vẫn ở Completed");
            ProgressManager.ResetAll();

            // Tuần 5: huy hiệu, giao diện truy tìm, thuyết minh
            Check(Badges.Special.All(b => !string.IsNullOrEmpty(Badges.Title(b)) && Badges.Title(b) != b)
                  && core.All(c => Badges.Title(Badges.ArtifactPrefix + c.id).Contains(c.displayName)), "Huy hiệu có tên hiển thị");
            var sceneText = System.IO.File.Exists("Assets/_Project/Scenes/ARScan.unity") ? System.IO.File.ReadAllText("Assets/_Project/Scenes/ARScan.unity") : "";
            Check(SceneHasScript(sceneText, "HuntUI") && SceneHasScript(sceneText, "QuizUI"), "Scene ARScan có HuntUI và QuizUI");
            long logStart = System.IO.File.Exists(EvalLog.FilePath) ? new System.IO.FileInfo(EvalLog.FilePath).Length : 0;
            HuntUiFlow(core, Check);
            Check(SceneHasScript(sceneText, "GuideUI"), "Scene ARScan có GuideUI (hướng dẫn nhanh)");
            GuideUiFlow(core, Check);

            // Tuần 7: điều khiển mô hình kiểu bàn xoay
            {
                const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var card = new GameObject("CardTest");
                var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                m.transform.SetParent(card.transform, false);
                m.transform.localScale = Vector3.one * 0.1f; m.transform.localPosition = new Vector3(0, 0.05f, 0);
                try
                {
                    var mi = m.AddComponent<MuseumCompanion.Interaction.ModelInteraction>();
                    mi.CaptureBase();
                    var p0 = m.transform.localPosition; var r0 = m.transform.localRotation; var s0 = m.transform.localScale;
                    typeof(MuseumCompanion.Interaction.ModelInteraction).GetMethod("Apply", BF).Invoke(mi, null);
                    Check((m.transform.localPosition - p0).magnitude < 1e-5f && Quaternion.Angle(m.transform.localRotation, r0) < 0.01f
                          && (m.transform.localScale - s0).magnitude < 1e-5f, "Mô hình: chưa thao tác thì giữ nguyên vị trí, hướng, tỉ lệ");
                    var drag = typeof(MuseumCompanion.Interaction.ModelInteraction).GetMethod("Drag", BF);
                    for (int i = 0; i < 50; i++) drag.Invoke(mi, new object[] { new Vector2(0, 5000), 0.016f });
                    float tp = (float)typeof(MuseumCompanion.Interaction.ModelInteraction).GetField("tPitch", BF).GetValue(mi);
                    Check(Mathf.Abs(tp) <= 70.01f, "Mô hình: vuốt dọc mạnh vẫn không nghiêng quá 70° (không lộn ngược)");
                }
                finally { Object.DestroyImmediate(card); }
            }

            Week7(core, Check);

            // Tuần 6: nhật ký buổi đánh giá
            string log = System.IO.File.Exists(EvalLog.FilePath) ? System.IO.File.ReadAllText(EvalLog.FilePath) : "";
            string fresh = log.Length >= logStart ? log.Substring((int)System.Math.Min(logStart, log.Length)) : log;
            Check(log.StartsWith("session,time,event,artifact,detail") && fresh.Contains(",hunt_wrongtarget,") && fresh.Contains(",quiz,")
                  && fresh.Contains(",badge,") && fresh.Contains(",reset,"), "EvalLog ghi quét nhầm, quiz, huy hiệu, xóa tiến độ");
            int clips = core.Sum(c => (c.narration.child ? 1 : 0) + (c.narration.student ? 1 : 0) + (c.narration.adult ? 1 : 0));
            Debug.Log($"[SmokeTest] INFO thuyết minh đã gán: {clips}/{core.Count * 3}");

            Debug.Log($"[SmokeTest] KẾT QUẢ: {(fail == 0 ? "TẤT CẢ ĐẠT" : fail + " MỤC LỖI")}");
        }
        /// <summary>Tuần 7: 7 hiện vật mới, Khu C, dòng thời gian, chạm để nghe/thắp đèn, kích thước thật, thẻ mới.</summary>
        static void Week7(System.Collections.Generic.List<ArtifactData> core, System.Action<bool, string> Check)
        {
            var all = ArtifactRegistry.All;
            var extra = all.Where(a => !a.isCore).ToList();
            Check(extra.Count == 7 && ArtifactRegistry.InZone(MuseumZone.Sculpture).Count() == 3, "Tuần 7: 7 hiện vật làm thêm, Khu C có 3 hiện vật");
            Check(core.Count == 8 && core.All(a => a.zone != MuseumZone.Sculpture), "Tuần 7: trò chơi truy tìm vẫn 8 bước");
            Check(extra.All(a => !a.GetDescription(AgeLevel.Child).Contains("TODO") && a.hotspots.Count >= 2
                  && a.GetQuiz(AgeLevel.Child).Count >= 2 && a.GetQuiz(AgeLevel.Student).Count >= 2 && a.GetQuiz(AgeLevel.Adult).Count >= 2),
                  "Tuần 7: hiện vật mới có nội dung 3 độ tuổi, ≥2 điểm chạm, ≥2 câu đố mỗi độ tuổi");
            Check(all.All(a => a.thumbnail != null), "Tuần 7: mọi hiện vật có ảnh nhỏ cho bộ sưu tập, dòng thời gian");
            Check(all.All(a => Resources.Load<Texture2D>($"Targets/{a.targetName}") != null), "Tuần 7: có ảnh thẻ (Resources/Targets) cho cả 15 hiện vật");
            Check(all.All(a => a.yearFrom <= a.yearTo && (a.yearFrom != 0 || a.yearTo != 0)), "Tuần 7: mọi hiện vật có năm cho dòng thời gian");
            var eras = all.Select(MuseumCompanion.UI.TimelineUI.EraOf).Distinct().Count();
            Check(eras == MuseumCompanion.UI.TimelineUI.Eras.Length, $"Dòng thời gian: cả {eras} thời kỳ đều có hiện vật");
            ArtifactRegistry.TryGetById("sahuynh_earring", out var ear);
            ArtifactRegistry.TryGetById("ceramic_battrang_teapot", out var pot);
            Check(MuseumCompanion.UI.TimelineUI.EraOf(ear) == 0 && MuseumCompanion.UI.TimelineUI.EraOf(pot) == 3
                  && MuseumCompanion.UI.TimelineUI.FormatYears(-300, -100) == "300–100 TCN" && MuseumCompanion.UI.TimelineUI.FormatYears(1264, 1264) == "năm 1264",
                  "Dòng thời gian: xếp đúng thời kỳ, ghi năm TCN");

            // huy hiệu ở chế độ tham quan
            ProgressManager.ResetAll();
            var sculpt = ArtifactRegistry.InZone(MuseumZone.Sculpture).ToList();
            Badges.OnFreeQuiz(sculpt[0], 1, 4);
            Check(!ProgressManager.HasBadge(Badges.ArtifactPrefix + sculpt[0].id), "Huy hiệu tự do: chưa đạt câu đố thì chưa có huy hiệu");
            foreach (var a in sculpt) Badges.OnFreeQuiz(a, 3, 4);
            Badges.OnFreeQuiz(core[0], 4, 4);
            Check(sculpt.All(a => ProgressManager.HasBadge(Badges.ArtifactPrefix + a.id)) && ProgressManager.HasBadge(Badges.ZoneSculpture)
                  && !ProgressManager.HasBadge(Badges.ArtifactPrefix + core[0].id),
                  "Huy hiệu tự do: qua đủ 3 câu đố Khu C → huy hiệu Thợ chạm kinh thành; hiện vật bắt buộc chỉ nhận trong truy tìm");
            ProgressManager.ResetAll();

            // chạm để nghe / thắp đèn
            ArtifactRegistry.TryGetById("dongson_lamp_kneeling", out var lamp);
            ArtifactRegistry.TryGetById("sculpture_bell_dragon", out var bell);
            Check(lamp.tapAction == "lamp" && lamp.lightPoints.Count == 4 && bell.tapAction == "bell" && core[0].tapAction == "drum",
                  "Tương tác chạm: trống, chuông, đèn 4 ngọn lửa");
            var inst = Object.Instantiate(lamp.modelPrefab);
            try
            {
                var fx = MuseumCompanion.Interaction.ArtifactTapFx.Attach(inst, lamp);
                int flames = inst.GetComponentsInChildren<Light>(true).Length;
                fx.Tap();
                bool on = fx.Lit; fx.Tap();
                Check(fx != null && flames == 4 && on && !fx.Lit && inst.GetComponent<BoxCollider>() != null,
                      "Đèn: chạm lần 1 thắp 4 ngọn lửa, lần 2 tắt; mô hình có vùng chạm");
            }
            finally { Object.DestroyImmediate(inst); }
        }

        /// <summary>Chạy luồng giao diện truy tìm trong Editor: gọi Awake/OnEnable bằng reflection rồi bấm nút như người dùng.</summary>
        static void HuntUiFlow(System.Collections.Generic.List<ArtifactData> core, System.Action<bool, string> Check)
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            void Call(object o, string m, params object[] args) => o.GetType().GetMethod(m, F, null, args.Select(x => x.GetType()).ToArray(), null).Invoke(o, args);
            T Get<T>(object o, string f) => (T)o.GetType().GetField(f, F).GetValue(o);
            ProgressManager.ResetAll();
            var go = new GameObject("HuntTest", typeof(RectTransform));
            var cards = core.Take(3).Select(a => new CardPresence(a, _ => { })).ToArray();
            try
            {
                var quiz = go.AddComponent<MuseumCompanion.UI.QuizUI>();
                var ui = go.AddComponent<MuseumCompanion.UI.HuntUI>();
                Call(quiz, "Awake"); Call(quiz, "OnEnable"); Call(ui, "Awake"); Call(ui, "OnEnable");
                var popup = Get<GameObject>(ui, "popup");
                string Title() => popup.activeSelf ? Get<UnityEngine.UI.Text>(ui, "popupTitle").text : "";
                void Primary() => Get<UnityEngine.UI.Button>(ui, "primary").onClick.Invoke();

                ui.SetActive(true);
                Check(ui.Machine.State == HuntState.ShowClue && Title().StartsWith("Gợi ý 1/"), "UI truy tìm: bật chế độ → thẻ gợi ý 1");
                Primary();
                var primary = Get<UnityEngine.UI.Button>(ui, "primary"); var secondary = Get<UnityEngine.UI.Button>(ui, "secondary");
                string Body() => Get<UnityEngine.UI.Text>(ui, "popupBody").text;
                Check(!popup.activeSelf && !ExhibitEvents.Paused, "UI truy tìm: Bắt đầu tìm → đóng bảng, quét được");
                cards[1].Track(true);
                Check(ui.Machine.State == HuntState.WrongTarget && Title() == "Chưa đúng rồi!" && Body().Contains(core[1].displayName)
                      && !cards[1].Shown && !ProgressManager.IsUnlocked(core[1].id), "UI truy tìm: quét sai → bảng Chưa đúng rồi, ẩn mô hình");
                cards[0].Track(true); cards[2].Track(true); Call(ui, "Update");
                Check(ui.Machine.State == HuntState.WrongTarget && !cards[0].Shown && !cards[2].Shown && !ProgressManager.IsUnlocked(core[0].id),
                      "UI truy tìm: đang mở bảng thì chĩa vào thẻ nào cũng không chạy");
                cards[0].OutOfView(); cards[2].OutOfView();
                Primary();
                Call(ui, "Update");
                Check(ui.Machine.State == HuntState.WaitForScan && !popup.activeSelf && cards[1].Shown, "UI truy tìm: Tìm lại → thẻ sai còn trong khung hình không báo lặp lại");
                cards[1].Track(false); cards[1].Track(true);
                Check(ui.Machine.State == HuntState.WaitForScan, "UI truy tìm: thẻ sai chập chờn dưới 1 giây không báo lại");
                ui.GetType().GetField("reseeDelay", F).SetValue(ui, -1f);
                cards[1].Track(false); cards[1].Track(true);
                Check(ui.Machine.State == HuntState.WrongTarget, "UI truy tìm: đưa thẻ sai ra rồi quét lại → báo sai lần nữa");
                secondary.onClick.Invoke();
                Check(Title().StartsWith("Gợi ý 1/") && ExhibitEvents.Paused, "UI truy tìm: Xem gợi ý → bảng gợi ý, vẫn dừng quét");
                cards[0].Track(true);
                Check(!cards[0].Shown && ui.Machine.State == HuntState.WrongTarget, "UI truy tìm: đang xem gợi ý thì thẻ đúng cũng chưa tính");
                Primary();
                var nextBtn = Get<UnityEngine.UI.Button>(ui, "nextButton");
                Check(ui.Machine.State == HuntState.Reward && Title() == "Tìm thấy rồi!" && nextBtn.gameObject.activeSelf && cards[0].Shown && !cards[1].Shown
                      && ProgressManager.IsUnlocked(core[0].id) && ProgressManager.HasBadge(Badges.ArtifactPrefix + core[0].id),
                      "UI truy tìm: bấm nút xong, thẻ đúng có sẵn trong khung hình → tìm thấy, chỉ giữ mô hình vừa tìm");
                cards[1].OutOfView();
                secondary.onClick.Invoke();
                Check(!popup.activeSelf && nextBtn.gameObject.activeSelf && !ExhibitEvents.Paused, "UI truy tìm: Khám phá → đóng bảng, còn nút gợi ý tiếp theo");
                quiz.Open(core[0]);
                var qs = Get<System.Collections.Generic.List<QuizQuestion>>(quiz, "questions");
                var order = Get<int[]>(quiz, "order");
                int CorrectSlot(int q) => System.Array.IndexOf(order, qs[q].correctIndex);
                var slots = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < 200; i++) { Call(quiz, "ShowQuestion"); slots.Add(CorrectSlot(0)); }
                for (int i = 0; i < qs.Count; i++) { Call(quiz, "Answer", CorrectSlot(i)); Call(quiz, "Next"); }
                quiz.Close();
                Check(ui.Machine.State == HuntState.Reward && ProgressManager.Data.quizResults.Count == 1
                      && ProgressManager.Data.quizResults[0].correct == qs.Count && slots.Count == 4 && !slots.Contains(-1),
                      "Câu đố tự chọn: đáp án đúng xáo đủ 4 vị trí, ghi điểm 1 lần, không đổi bước truy tìm");
                nextBtn.onClick.Invoke();
                Check(ui.Machine.State == HuntState.ShowClue && Title().StartsWith("Gợi ý 2/"), "UI truy tìm: sang gợi ý 2");
                Check(!cards[0].Shown, "UI truy tìm: mở gợi ý mới → ẩn mô hình cũ");
                Primary();
                Check(ui.Machine.State == HuntState.WaitForScan && cards[0].Shown, "UI truy tìm: thẻ vừa tìm thấy còn trong khung hình không bị báo sai ngay");
                cards[0].Track(false); cards[0].Track(true);
                Check(ui.Machine.State == HuntState.WrongTarget && Body().Contains("đã tìm thấy"), "UI truy tìm: quét lại thẻ đã tìm thấy → báo đã tìm thấy rồi");
                cards[0].OutOfView();
                Primary();
                cards[1].Track(true);
                Check(ui.Machine.State == HuntState.Reward && Title() == "Tìm thấy rồi!", "UI truy tìm: tìm lại rồi quét đúng → tìm thấy");
                ui.SetActive(false);
                Check(!MuseumCompanion.Game.DiscoveryRecorder.Suspended && !popup.activeSelf && !ExhibitEvents.Paused, "UI truy tìm: thoát chế độ");
                Call(ui, "OnDisable"); Call(quiz, "OnDisable");
            }
            catch (System.Exception e) { Check(false, "UI truy tìm: lỗi " + e); }
            finally { foreach (var c in cards) c.Dispose(); ExhibitEvents.ClearPause(); Object.DestroyImmediate(go); ProgressManager.ResetAll(); }
        }

        /// <summary>Hướng dẫn nhanh: tự hiện lần đầu, tạm dừng quét, trả đúng trạng thái khi đóng, kể cả lúc đang chơi truy tìm.</summary>
        static void GuideUiFlow(System.Collections.Generic.List<ArtifactData> core, System.Action<bool, string> Check)
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            void Call(object o, string m, params object[] args) => o.GetType().GetMethod(m, F, null, args.Select(x => x.GetType()).ToArray(), null).Invoke(o, args);
            T Get<T>(object o, string f) => (T)o.GetType().GetField(f, F).GetValue(o);
            const string pref = "mc.guideSeen";
            bool seenBefore = PlayerPrefs.HasKey(pref); // trả lại trạng thái máy đang dùng sau khi kiểm thử
            ProgressManager.ResetAll();
            var go = new GameObject("GuideTest", typeof(RectTransform));
            var cards = core.Take(2).Select(a => new CardPresence(a, _ => { })).ToArray();
            try
            {
                var quiz = go.AddComponent<MuseumCompanion.UI.QuizUI>();
                var hunt = go.AddComponent<MuseumCompanion.UI.HuntUI>();
                Call(quiz, "Awake"); Call(quiz, "OnEnable"); Call(hunt, "Awake"); Call(hunt, "OnEnable");
                hunt.GetType().GetField("reseeDelay", F).SetValue(hunt, -1f);
                var guide = go.AddComponent<MuseumCompanion.UI.GuideUI>();
                Call(guide, "Awake");
                guide.minPageSeconds = -1f; // kiểm thử lật trang liền nhau
                string Step() => Get<UnityEngine.UI.Text>(guide, "step").text;
                var next = Get<UnityEngine.UI.Button>(guide, "next"); var skip = Get<UnityEngine.UI.Button>(guide, "skip");
                string Label(UnityEngine.UI.Button b) => b.GetComponentInChildren<UnityEngine.UI.Text>(true).text;
                var help = go.transform.Find("GuideButton").GetComponent<UnityEngine.UI.Button>();
                Check(go.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).Length == 7 && go.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).All(r => r.texture != null),
                      "Hướng dẫn: đủ 7 hình minh họa");

                MuseumCompanion.UI.GuideUI.Forget();
                Call(guide, "Start");
                Check(guide.IsOpen && ExhibitEvents.Paused && Step().EndsWith("1/3") && skip.gameObject.activeSelf, "Hướng dẫn: tự hiện ở lần đầu vào màn quét, dừng quét");
                cards[1].Track(true);
                Check(!cards[1].Shown && !ProgressManager.IsUnlocked(core[1].id), "Hướng dẫn: đang mở thì chĩa vào thẻ không hiện mô hình");
                next.onClick.Invoke();
                bool page2 = Step().EndsWith("2/3") && Label(next) == "Tiếp";
                next.onClick.Invoke();
                Check(page2 && Step().EndsWith("3/3") && Label(next) == "Bắt đầu" && !skip.gameObject.activeSelf, "Hướng dẫn: bấm Tiếp qua 3 bước, bước cuối là Bắt đầu");
                next.onClick.Invoke();
                Check(!guide.IsOpen && !ExhibitEvents.Paused && cards[1].Shown && MuseumCompanion.UI.GuideUI.Seen, "Hướng dẫn: Bắt đầu → đóng, quét được ngay thẻ có sẵn trong khung hình");
                Call(guide, "Start");
                Check(!guide.IsOpen && !ExhibitEvents.Paused, "Hướng dẫn: lần sau vào màn quét không tự hiện lại");
                help.onClick.Invoke();
                bool reopened = guide.IsOpen && Step().EndsWith("1/3") && !cards[1].Shown;
                guide.minPageSeconds = 10f; next.onClick.Invoke(); next.onClick.Invoke();
                Check(Step().EndsWith("1/3"), "Hướng dẫn: chạm liên tiếp quá nhanh không nhảy cóc trang");
                guide.minPageSeconds = -1f;
                skip.onClick.Invoke();
                Check(reopened && !guide.IsOpen && !ExhibitEvents.Paused && cards[1].Shown, "Hướng dẫn: nút ? mở lại từ bước 1, Bỏ qua thì đóng và quét tiếp");
                cards[1].OutOfView(); cards[1].Hide();

                // đang chơi truy tìm
                var popup = Get<GameObject>(hunt, "popup");
                hunt.SetActive(true);
                help.onClick.Invoke();
                cards[0].Track(true);
                skip.onClick.Invoke();
                Check(hunt.Machine.State == HuntState.ShowClue && popup.activeSelf && ExhibitEvents.Paused && !cards[0].Shown,
                      "Hướng dẫn: mở khi đang có bảng gợi ý, đóng lại thì bảng gợi ý vẫn giữ, chưa quét");
                cards[0].OutOfView();
                Get<UnityEngine.UI.Button>(hunt, "primary").onClick.Invoke();
                cards[1].Track(true);                                                   // thẻ sai
                Get<UnityEngine.UI.Button>(hunt, "primary").onClick.Invoke();           // Tìm lại, thẻ sai vẫn trong khung hình
                Call(hunt, "Update");
                help.onClick.Invoke(); cards[1].OutOfView(); skip.onClick.Invoke();     // cất thẻ sai trong lúc xem hướng dẫn
                bool waiting = hunt.Machine.State == HuntState.WaitForScan;
                cards[1].Track(true);
                Check(waiting && hunt.Machine.State == HuntState.WrongTarget, "Hướng dẫn: thẻ sai cất đi lúc xem hướng dẫn, quét lại vẫn báo sai");
                Get<UnityEngine.UI.Button>(hunt, "primary").onClick.Invoke();
                cards[1].OutOfView(); cards[1].Hide();
                help.onClick.Invoke(); cards[1].Track(true); cards[0].Track(true); skip.onClick.Invoke();
                Call(hunt, "Update");
                Check(hunt.Machine.State == HuntState.Reward && ProgressManager.IsUnlocked(core[0].id), "Hướng dẫn: đóng lại mà có cả thẻ đúng và thẻ sai trong khung hình → tính thẻ đúng");
                hunt.SetActive(false);

                MuseumCompanion.UI.GuideUI.Forget();
                Call(guide, "Start");
                Check(guide.IsOpen, "Hướng dẫn: xóa tiến độ cho người mới → hiện lại");
                skip.onClick.Invoke();
                Call(hunt, "OnDisable"); Call(quiz, "OnDisable");
            }
            catch (System.Exception e) { Check(false, "Hướng dẫn: lỗi " + e); }
            finally
            {
                foreach (var c in cards) c.Dispose();
                ExhibitEvents.ClearPause();
                Object.DestroyImmediate(go);
                ProgressManager.ResetAll();
                if (seenBefore) PlayerPrefs.SetInt(pref, 1); else PlayerPrefs.DeleteKey(pref);
                PlayerPrefs.Save();
            }
        }

        static bool SceneHasScript(string sceneText, string className)
        {
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets($"{className} t:MonoScript"))
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == className && sceneText.Contains(guid)) return true;
            }
            return false;
        }

            /// <summary>Điểm gần nhất trên tam giác abc (Ericson, Real-Time Collision Detection 5.1.5).</summary>
        static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0 && d2 <= 0) return a;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0 && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0 && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float den = 1f / (va + vb + vc);
            return a + ab * (vb * den) + ac * (vc * den);
        }
    }
}
