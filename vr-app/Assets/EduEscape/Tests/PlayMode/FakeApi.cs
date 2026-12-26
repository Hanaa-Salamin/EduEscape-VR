using System;
using System.Collections;
using System.Linq;

namespace EduEscape.Tests
{
    /// <summary>Backend replacement for tests. The first option of each question is the correct one.</summary>
    public class FakeApi : IEduEscapeApi
    {
        public static readonly string[] Names = { "Router", "Switch", "Wireless Access Point", "Network Interface Card", "Ethernet Cable" };

        public ApiError ComponentsError, QuestionsError, EvaluateError;
        public int ComponentCalls, QuestionCalls, EvaluateCalls;
        public int Version = 1;
        public string Edition = "first";
        public EvaluateRequest LastRequest;

        public IEnumerator GetComponents(Action<ApiResult<ComponentDto[]>> done)
        {
            ComponentCalls++;
            yield return null;
            done(Reply(ComponentsError, Names.Select((n, i) => new ComponentDto
                { componentId = i + 1, name = n, description = $"{n} description {Edition}", function = $"{n} function {Edition}" }).ToArray()));
        }

        public IEnumerator GetQuestions(Action<ApiResult<QuestionDto[]>> done)
        {
            QuestionCalls++;
            yield return null;
            done(Reply(QuestionsError, Names.Select((n, i) => new QuestionDto
            {
                questionId = i + 1, componentId = i + 1, contentVersion = Version, questionText = $"What is a {n}? ({Edition})",
                options = Enumerable.Range(1, 4).Select(o => new OptionDto { optionId = (i + 1) * 10 + o, text = $"Option {o} for {n}" }).ToArray()
            }).ToArray()));
        }

        public IEnumerator EvaluateQuiz(EvaluateRequest request, Action<ApiResult<EvaluateResponse>> done)
        {
            EvaluateCalls++;
            LastRequest = request;
            yield return null;
            yield return null;
            var score = request.answers.Count(a => a.optionId == a.questionId * 10 + 1);
            done(Reply(EvaluateError, new EvaluateResponse { score = score, totalQuestions = 5, passed = score == 5 }));
        }

        private static ApiResult<T> Reply<T>(ApiError error, T value) =>
            error == ApiError.None ? ApiResult<T>.Success(value) : ApiResult<T>.Fail(error, "Problem: " + error);
    }
}
