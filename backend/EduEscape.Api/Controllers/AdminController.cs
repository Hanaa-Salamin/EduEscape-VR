using EduEscape.Api.Documentation;
using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Produces("application/json")]
[Route("api/v1/admin")]
public class AdminController(IAuthService auth, IQuestionService questions) : ControllerBase
{
    // API-04 (Public)
    /// <summary>API-04: administrator login</summary>
    /// <response code="200">Token for the Authorization header, valid for 60 minutes</response>
    /// <response code="400">User name or password missing: VALIDATION_ERROR</response>
    /// <response code="401">Wrong user name or password: INVALID_CREDENTIALS</response>
    [HttpPost("login")]
    [ProducesResponseType(200)]
    [ProducesResponseType<ErrorResponse>(400)]
    [ProducesResponseType<ErrorResponse>(401)]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login(AdminLoginDto dto) => Ok(await auth.LoginAsync(dto));

    // API-06 (Admin) - مع isCorrect
    /// <summary>API-06: questions with the correct answers</summary>
    /// <response code="200">Five questions; isCorrect marks the right option</response>
    [HttpGet("questions")]
    [ProducesResponseType(200)]

    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<AdminQuestionResponseDto>>> GetQuestions() =>
        Ok(await questions.GetAdminQuestionsAsync());
}
