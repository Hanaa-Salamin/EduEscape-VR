using System;
using System.Collections;

namespace EduEscape
{
    /// <summary>The three public endpoints the game uses. Tests replace it with a fake.</summary>
    public interface IEduEscapeApi
    {
        IEnumerator GetComponents(Action<ApiResult<ComponentDto[]>> done);
        IEnumerator GetQuestions(Action<ApiResult<QuestionDto[]>> done);
        IEnumerator EvaluateQuiz(EvaluateRequest request, Action<ApiResult<EvaluateResponse>> done);
    }
}
