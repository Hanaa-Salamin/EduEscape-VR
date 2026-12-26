using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EduEscape.Tests
{
    public class QuizTests : LabTest
    {
        [UnityTest]
        public IEnumerator SelectingTheDoor_StartsTheQuiz_AndIncompleteCannotBeSent()
        {
            AssertLocked();
            Assert.IsFalse(Screen.ShowsQuestion);
            yield return OpenQuiz();
            Assert.IsTrue(Screen.ShowsQuestion);
            Assert.AreEqual(5, Quiz.Session.Questions.Length);
            Assert.AreEqual(4, Screen.OptionButtons.Length);

            for (var i = 0; i < 4; i++) { Screen.OptionButtons[0].onClick.Invoke(); Screen.NextButton.onClick.Invoke(); }
            Assert.IsFalse(Screen.SubmitButton.interactable);
            Quiz.Submit();
            yield return null;
            Assert.AreEqual(0, Api.EvaluateCalls);
            Assert.AreEqual(QuizState.Answering, Quiz.State);
        }

        [UnityTest]
        public IEnumerator FiveCorrect_ShowsPass_OpensDoor_AndLeavingEndsTheGame()
        {
            yield return OpenQuiz();
            yield return Answer();
            Assert.IsTrue(Screen.SubmitButton.interactable);
            yield return Submit();
            Assert.AreEqual("PASS", Screen.TitleText);
            Assert.AreEqual("5/5", Screen.ScoreText);
            Assert.AreEqual(Screen.SuccessColor, Screen.ResultColor);
            Assert.IsTrue(Door.IsUnlocked);
            yield return Until(() => Door.IsOpen, "door", 4);
            Assert.IsFalse(Door.GetComponent<BoxCollider>().enabled);

            Assert.IsFalse(Game.IsCompleted);
            Origin.MoveCameraToWorldLocation(new Vector3(0, 1.6f, 5));
            yield return Until(() => Game.IsCompleted, "end of the game", 2);
            Assert.AreEqual("You escaped!", Message.Title);
        }

        [UnityTest]
        public IEnumerator FourCorrect_ShowsScoreAndTryAgain_AndRetryStartsOver()
        {
            yield return OpenQuiz();
            yield return Answer(wrong: 3);
            yield return Submit();
            Assert.AreEqual("4/5", Screen.ScoreText);
            Assert.AreEqual("TRY AGAIN", Screen.ActionText);
            Assert.AreEqual(Screen.FailureColor, Screen.ResultColor);
            AssertLocked();

            int questions = Api.QuestionCalls, evaluations = Api.EvaluateCalls;
            Screen.ActionButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(QuizState.Answering, Quiz.State);
            Assert.AreEqual(0, Quiz.Session.AnsweredCount);
            Assert.IsFalse(Screen.SubmitButton.interactable);
            Assert.AreEqual(questions, Api.QuestionCalls);
            Assert.AreEqual(evaluations, Api.EvaluateCalls);

            yield return Answer();
            yield return Submit();
            Assert.IsTrue(Door.IsUnlocked);
        }

        [UnityTest]
        public IEnumerator RepeatedSubmit_SendsOnce()
        {
            yield return OpenQuiz();
            yield return Answer();
            Screen.SubmitButton.onClick.Invoke();
            Screen.SubmitButton.onClick.Invoke();
            Quiz.Submit();
            yield return Until(() => Quiz.State == QuizState.Passed, "pass");
            Assert.AreEqual(1, Api.EvaluateCalls);
            Assert.AreEqual(5, Api.LastRequest.answers.Select(a => a.questionId).Distinct().Count());
        }

        [UnityTest]
        public IEnumerator FailedRequest_KeepsDoorLocked_AndCanBeSentAgain(
            [Values(ApiError.Network, ApiError.Server, ApiError.InvalidResponse, ApiError.Rejected)] ApiError error)
        {
            yield return OpenQuiz();
            yield return Answer();
            Api.EvaluateError = error;
            yield return Submit();
            Assert.AreEqual(QuizState.SubmitFailed, Quiz.State);
            Assert.AreEqual("TRY AGAIN", Screen.ActionText);
            AssertLocked();

            Api.EvaluateError = ApiError.None;
            Screen.ActionButton.onClick.Invoke();
            yield return Until(() => Quiz.State == QuizState.Passed, "second try");
            Assert.IsTrue(Door.IsUnlocked);
        }

        [UnityTest]
        public IEnumerator ChangedContent_ReloadsTheQuiz()
        {
            yield return OpenQuiz();
            yield return Answer();
            Api.EvaluateError = ApiError.ContentChanged;
            Api.Version = 2;
            Api.Edition = "second";
            yield return Submit();
            Assert.AreEqual(QuizState.ContentChanged, Quiz.State);
            Assert.AreEqual("RELOAD QUIZ", Screen.ActionText);
            AssertLocked();

            Api.EvaluateError = ApiError.None;
            Screen.ActionButton.onClick.Invoke();
            yield return Until(() => Quiz.State == QuizState.Answering, "reload");
            Assert.AreEqual(2, Quiz.Session.Questions[0].contentVersion);
            Assert.AreEqual(0, Quiz.Session.AnsweredCount);
        }

        [UnityTest]
        public IEnumerator QuestionsNotAvailable_ShowsRetry()
        {
            Api.QuestionsError = ApiError.Network;
            yield return OpenQuiz();
            Assert.AreEqual(QuizState.LoadFailed, Quiz.State);
            AssertLocked();
            Api.QuestionsError = ApiError.None;
            Screen.ActionButton.onClick.Invoke();
            yield return Until(() => Quiz.State == QuizState.Answering, "retry");
        }

        [UnityTest]
        public IEnumerator BeingBehindALockedDoor_DoesNotEndTheGame()
        {
            Origin.MoveCameraToWorldLocation(new Vector3(0, 1.6f, 5));
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Game.IsCompleted);
        }
    }
}
