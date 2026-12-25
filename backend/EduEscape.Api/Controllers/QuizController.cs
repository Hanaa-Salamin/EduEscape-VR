using EduEscape.Api.Documentation;
using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Produces("application/json")]
[Route("api/v1/quiz")]
public class QuizController(IQuizService service) : ControllerBase
{
    // API-03 (Public)
    /// <summary>API-03: check the five answers</summary>
    /// <remarks>Send one answer per question with the contentVersion from API-02. Nothing is stored.</remarks>
    /// <response code="200">Score; passed is true only for 5 of 5</response>
    /// <response code="400">INVALID_ANSWER_COUNT, DUPLICATE_QUESTION, UNKNOWN_QUESTION, INVALID_OPTION or VALIDATION_ERROR</response>
    /// <response code="409">A question was changed after it was loaded: QUIZ_CONTENT_CHANGED</response>
    [HttpPost("evaluate")]
    [ProducesResponseType(200)]
    [ProducesResponseType<ErrorResponse>(400)]
    [ProducesResponseType<ErrorResponse>(409)]
    public async Task<ActionResult<EvaluateQuizResponseDto>> Evaluate(EvaluateQuizRequestDto request) =>
        Ok(await service.EvaluateAsync(request));
}
