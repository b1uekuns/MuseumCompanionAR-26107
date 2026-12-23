using System.Collections.Generic;
using MuseumCompanion.Core;
using MuseumCompanion.Game;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>
    /// Câu đố của hiện vật đang xem, lọc theo độ tuổi (ArtifactData.GetQuiz).
    /// Mỗi câu: 4 đáp án xáo thứ tự mỗi lần hiện, chọn xong hiện đúng/sai và giải thích, bấm "Tiếp" sang câu sau.
    /// Hết câu: hiện điểm, ghi vào ProgressManager.RecordQuiz. Tự dựng giao diện trong canvas cha.
    /// </summary>
    public class QuizUI : MonoBehaviour
    {
        [Tooltip("Nút mở câu đố trên bảng thông tin")]
        [SerializeField] Button openButton;

        GameObject root;
        Text header, question, feedback;
        readonly Button[] options = new Button[4];
        readonly int[] order = { 0, 1, 2, 3 }; // order[ô trên màn hình] = chỉ số đáp án trong dữ liệu
        Button nextButton, closeButton;

        ArtifactData artifact;
        List<QuizQuestion> questions;
        int index, correct;
        bool answered;

        public bool IsOpen => root && root.activeSelf;

        void Awake()
        {
            var bg = UIFactory.Panel("QuizPanel", transform, UIFactory.Bg);
            UIFactory.Place(bg.rectTransform, 0f, 0f, 1f, 1f);
            root = bg.gameObject;

            header = UIFactory.Label("Header", bg.transform, "", 40, UIFactory.Accent, FontStyle.Bold);
            UIFactory.Place(header.rectTransform, 0.05f, 0.88f, 0.8f, 0.96f);
            closeButton = UIFactory.Button("Close", bg.transform, "X", 48);
            UIFactory.Place((RectTransform)closeButton.transform, 0.83f, 0.885f, 0.95f, 0.955f);
            closeButton.onClick.AddListener(Close);

            question = UIFactory.Label("Question", bg.transform, "", 52, Color.white, FontStyle.Bold);
            UIFactory.Place(question.rectTransform, 0.06f, 0.66f, 0.94f, 0.86f);

            for (int i = 0; i < 4; i++)
            {
                int k = i;
                options[i] = UIFactory.Button($"Option{i}", bg.transform, "", 42);
                float top = 0.62f - i * 0.1f;
                UIFactory.Place((RectTransform)options[i].transform, 0.08f, top - 0.085f, 0.92f, top);
                options[i].onClick.AddListener(() => Answer(k));
            }

            feedback = UIFactory.Label("Feedback", bg.transform, "", 38, Color.white, FontStyle.Italic);
            UIFactory.Place(feedback.rectTransform, 0.06f, 0.13f, 0.94f, 0.22f);
            nextButton = UIFactory.Button("Next", bg.transform, "Tiếp", 46);
            UIFactory.Place((RectTransform)nextButton.transform, 0.25f, 0.04f, 0.75f, 0.11f);
            nextButton.onClick.AddListener(Next);

            root.SetActive(false);
            if (openButton) openButton.onClick.AddListener(OpenCurrent);
        }

        void OnEnable() { ExhibitEvents.Found += OnFound; }
        void OnDisable() { ExhibitEvents.Found -= OnFound; }

        void OnFound(ArtifactData a)
        {
            if (openButton) openButton.interactable = a != null && a.GetQuiz(AgeModeManager.Current).Count > 0;
        }

        public void OpenCurrent() => Open(ExhibitEvents.Current);

        public void Open(ArtifactData a)
        {
            if (a == null) return;
            questions = a.GetQuiz(AgeModeManager.Current);
            if (questions.Count == 0) return;
            artifact = a;
            index = 0; correct = 0;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            ShowQuestion();
        }

        void ShowQuestion()
        {
            var q = questions[index];
            answered = false;
            header.text = $"Câu đố · {artifact.displayName} · {index + 1}/{questions.Count}";
            question.text = q.question;
            Shuffle(q.options != null ? Mathf.Min(q.options.Length, 4) : 0);
            for (int i = 0; i < 4; i++)
            {
                int k = order[i];
                bool has = q.options != null && k < q.options.Length && !string.IsNullOrEmpty(q.options[k]);
                options[i].gameObject.SetActive(has);
                if (!has) continue;
                UIFactory.SetLabel(options[i], $"{(char)('A' + i)}. {q.options[k]}");
                options[i].image.color = UIFactory.ButtonColor;
                options[i].interactable = true;
            }
            feedback.text = "";
            nextButton.gameObject.SetActive(false);
        }

        /// <summary>Xáo n đáp án đầu (Fisher–Yates) để vị trí đáp án đúng không đoán trước được.</summary>
        void Shuffle(int n)
        {
            for (int i = 0; i < 4; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
        }

        /// <summary>Ô trên màn hình đang chứa đáp án đúng của câu hiện tại.</summary>
        int CorrectSlot() => System.Array.IndexOf(order, questions[index].correctIndex);

        void Answer(int i)
        {
            if (answered) return;
            answered = true;
            var q = questions[index];
            bool ok = q.IsCorrect(order[i]);
            if (ok) correct++;
            if (ok) Fx.Correct(); else Fx.Wrong();
            options[i].image.color = ok ? UIFactory.Correct : UIFactory.Wrong;
            options[CorrectSlot()].image.color = UIFactory.Correct;
            foreach (var b in options) b.interactable = false;
            feedback.text = (ok ? "Chính xác! " : "Chưa đúng. ") + q.explanation;
            UIFactory.SetLabel(nextButton, index + 1 < questions.Count ? "Tiếp" : "Xem kết quả");
            nextButton.gameObject.SetActive(true);
        }

        void Next()
        {
            if (index + 1 < questions.Count) { index++; ShowQuestion(); return; }
            if (index >= questions.Count) { Close(); return; } // đang ở màn kết quả
            ShowResult();
        }

        void ShowResult()
        {
            ProgressManager.RecordQuiz(artifact.id, correct, questions.Count);
            Badges.OnFreeQuiz(artifact, correct, questions.Count);
            bool pass = HuntStateMachine.Passed(correct, questions.Count);
            header.text = $"Kết quả · {artifact.displayName}";
            question.text = $"Bạn trả lời đúng {correct}/{questions.Count} câu";
            foreach (var b in options) b.gameObject.SetActive(false);
            feedback.text = pass ? "Tuyệt vời! Bạn đã hiểu rất rõ về hiện vật này." : "Hãy xem lại bảng thông tin và thử lại nhé!";
            UIFactory.SetLabel(nextButton, "Đóng");
            index = questions.Count; // đánh dấu đang ở màn kết quả
            Debug.Log($"[Quiz] {artifact.id}: {correct}/{questions.Count}");
        }

        public void Close() { if (root) root.SetActive(false); }
    }
}
