using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EduEscape
{
    /// <summary>The screen next to the exit door. It only draws the state of the QuizController.</summary>
    public class QuizPanel : MonoBehaviour
    {
        [SerializeField] private QuizController quiz;

        [Header("Message page (idle, loading, errors, result)")]
        [SerializeField] private GameObject messagePage;
        [SerializeField] private Image messageBackground;
        [SerializeField] private TMP_Text messageTitle;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text messageBody;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text actionLabel;

        [Header("Question page")]
        [SerializeField] private GameObject questionPage;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private Button[] optionButtons;
        [SerializeField] private TMP_Text[] optionLabels;
        [SerializeField] private Image[] progressDots;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button submitButton;

        [Header("Colours")]
        [SerializeField] private Color normal = new Color32(0x1B, 0x2A, 0x41, 0xFF);
        [SerializeField] private Color selected = new Color32(0x0E, 0x7C, 0xC4, 0xFF);
        [SerializeField] private Color dotEmpty = new Color32(0x3A, 0x4A, 0x63, 0xFF);
        [SerializeField] private Color success = new Color32(0x12, 0x7A, 0x3E, 0xFF);
        [SerializeField] private Color failure = new Color32(0xA8, 0x1E, 0x2B, 0xFF);
        [SerializeField] private Color neutral = new Color32(0x10, 0x1B, 0x2D, 0xFF);

        private int _index;
        private QuizState _lastState = QuizState.Closed;

        public string TitleText => messageTitle.text;
        public string ScoreText => scoreText.text;
        public Color ResultColor => messageBackground.color;
        public Color SuccessColor => success;
        public Color FailureColor => failure;
        public Button ActionButton => actionButton;
        public string ActionText => actionLabel.text;
        public Button SubmitButton => submitButton;
        public Button NextButton => nextButton;
        public Button[] OptionButtons => optionButtons;
        public bool ShowsQuestion => questionPage.activeSelf;

        private void Awake()
        {
            for (var i = 0; i < optionButtons.Length; i++)
            {
                var option = i;
                optionButtons[i].onClick.AddListener(() => SelectOption(option));
            }
            previousButton.onClick.AddListener(() => Move(-1));
            nextButton.onClick.AddListener(() => Move(1));
            submitButton.onClick.AddListener(quiz.Submit);
            actionButton.onClick.AddListener(OnAction);
        }

        private void OnEnable() { quiz.Changed += Refresh; Refresh(); }
        private void OnDisable() => quiz.Changed -= Refresh;

        private void SelectOption(int option)
        {
            var q = quiz.Session.Questions[_index];
            quiz.Select(q.questionId, q.options[option].optionId);
        }

        private void Move(int step)
        {
            _index = Mathf.Clamp(_index + step, 0, quiz.Session.Questions.Length - 1);
            Refresh();
        }

        private void OnAction()
        {
            switch (quiz.State)
            {
                case QuizState.Closed: quiz.Open(); break;
                case QuizState.LoadFailed:
                case QuizState.ContentChanged: quiz.Reload(); break;
                case QuizState.SubmitFailed: quiz.Submit(); break;
                case QuizState.Failed: quiz.Retry(); break;
            }
        }

        private void Refresh()
        {
            var state = quiz.State;
            if (state == QuizState.Answering && _lastState != QuizState.Answering) _index = 0;
            _lastState = state;

            questionPage.SetActive(state == QuizState.Answering);
            messagePage.SetActive(state != QuizState.Answering);

            switch (state)
            {
                case QuizState.Answering: ShowQuestion(); break;
                case QuizState.Closed: ShowMessage("EXIT QUIZ", "", "Select the exit door to start. Answer all five questions correctly to unlock it.", null, neutral); break;
                case QuizState.Loading: ShowMessage("LOADING", "", "Getting the questions...", null, neutral); break;
                case QuizState.Submitting: ShowMessage("CHECKING", "", "Sending your answers...", null, neutral); break;
                case QuizState.LoadFailed:
                case QuizState.SubmitFailed: ShowMessage("CONNECTION PROBLEM", "", quiz.ErrorMessage + "\nThe door stays locked.", "TRY AGAIN", neutral); break;
                case QuizState.ContentChanged: ShowMessage("QUIZ UPDATED", "", quiz.ErrorMessage, "RELOAD QUIZ", neutral); break;
                case QuizState.Passed: ShowMessage("PASS", Score(), "The exit door is unlocked.", null, success); break;
                case QuizState.Failed: ShowMessage("NOT PASSED", Score(), "You need all answers correct. The door stays locked.", "TRY AGAIN", failure); break;
            }
        }

        private string Score() => $"{quiz.Result.score}/{quiz.Result.totalQuestions}";

        private void ShowMessage(string title, string score, string body, string action, Color background)
        {
            messageBackground.color = background;
            messageTitle.text = title;
            scoreText.gameObject.SetActive(score != "");
            scoreText.text = score;
            messageBody.text = body;
            actionButton.gameObject.SetActive(action != null);
            actionLabel.text = action ?? "";
        }

        private void ShowQuestion()
        {
            var questions = quiz.Session.Questions;
            var q = questions[_index];
            progressText.text = $"QUESTION {_index + 1} OF {questions.Length}";
            questionText.text = q.questionText;
            for (var i = 0; i < optionButtons.Length; i++)
            {
                optionLabels[i].text = (char)('A' + i) + ".  " + q.options[i].text;
                optionButtons[i].image.color = quiz.Session.IsSelected(q.questionId, q.options[i].optionId) ? selected : normal;
            }
            for (var i = 0; i < progressDots.Length; i++)
            {
                progressDots[i].color = quiz.Session.IsAnswered(questions[i].questionId) ? selected : dotEmpty;
                progressDots[i].transform.localScale = Vector3.one * (i == _index ? 1.5f : 1f);
            }
            previousButton.interactable = _index > 0;
            nextButton.interactable = _index < questions.Length - 1;
            submitButton.interactable = quiz.Session.IsComplete;
        }
    }
}
