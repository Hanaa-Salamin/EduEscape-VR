using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Route("api/v1/quiz")]
public class QuizController(IQuizService service) : ControllerBase
{
    // API-03 (Public)
    [HttpPost("evaluate")]
    public async Task<ActionResult<EvaluateQuizResponseDto>> Evaluate(EvaluateQuizRequestDto request) =>
        Ok(await service.EvaluateAsync(request));
}
