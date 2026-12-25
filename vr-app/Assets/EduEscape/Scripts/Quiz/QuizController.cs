using System;
using UnityEngine;

namespace EduEscape
{
    public enum QuizState { Closed, Loading, LoadFailed, Answering, Submitting, SubmitFailed, ContentChanged, Failed, Passed }

    /// <summary>
    /// Runs the exit quiz. The backend decides the result; this class only passes it on.
    /// The view and the door listen to its events (Observer).
    /// </summary>
    public class QuizController : MonoBehaviour
    {
        private IEduEscapeApi _api;

        public QuizState State { get; private set; } = QuizState.Closed;
        public QuizSession Session { get; private set; }
        public EvaluateResponse Result { get; private set; }
        public string ErrorMessage { get; private set; }

        public event Action Changed;
        /// <summary>Raised only after a valid 5/5 reply from the backend.</summary>
        public event Action Passed;

        public void Initialize(IEduEscapeApi api) => _api = api;

        /// <summary>The player tries to leave (BR-06). Does nothing if the quiz is already open.</summary>
        public void Open()
        {
            if (State == QuizState.Closed || State == QuizState.LoadFailed) LoadQuestions();
        }

        /// <summary>Starts again with fresh questions after an error or changed content (BR-22).</summary>
        public void Reload()
        {
            if (State == QuizState.LoadFailed || State == QuizState.ContentChanged) LoadQuestions();
        }

        public void Select(int questionId, int optionId)
        {
            if (State == QuizState.Answering && Session.Select(questionId, optionId)) Changed?.Invoke();
        }

        /// <summary>Sends the answers once. Incomplete quizzes and repeated presses are ignored.</summary>
        public void Submit()
        {
            if (State != QuizState.Answering && State != QuizState.SubmitFailed) return;
            if (!Session.IsComplete) return;

            Set(QuizState.Submitting);
            StartCoroutine(_api.EvaluateQuiz(Session.BuildRequest(), OnEvaluated));
        }

        /// <summary>TRY AGAIN after a failed quiz: clears every selection (BR-13).</summary>
        public void Retry()
        {
            if (State != QuizState.Failed) return;
            Session.Clear();
            Result = null;
            Set(QuizState.Answering);
        }

        private void LoadQuestions()
        {
            if (_api == null)
            {
                Set(QuizState.LoadFailed, "The server is not connected yet. Please try again.");
                return;
            }
            Session = null;
            Set(QuizState.Loading);
            StartCoroutine(_api.GetQuestions(r =>
            {
                if (r.Ok) Session = new QuizSession(r.Value);
                Set(r.Ok ? QuizState.Answering : QuizState.LoadFailed, r.Message);
            }));
        }

        private void OnEvaluated(ApiResult<EvaluateResponse> r)
        {
            if (!r.Ok)
            {
                Set(r.Error == ApiError.ContentChanged ? QuizState.ContentChanged : QuizState.SubmitFailed, r.Message);
                return;
            }
            Result = r.Value;
            Set(Result.passed ? QuizState.Passed : QuizState.Failed);
            if (Result.passed) Passed?.Invoke();
        }

        private void Set(QuizState state, string error = null)
        {
            State = state;
            ErrorMessage = error;
            Changed?.Invoke();
        }
    }
}
