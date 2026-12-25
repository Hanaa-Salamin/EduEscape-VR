using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
public class AdminController(IAuthService auth, IQuestionService questions) : ControllerBase
{
    // API-04 (Public)
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login(AdminLoginDto dto) => Ok(await auth.LoginAsync(dto));

    // API-06 (Admin) - مع isCorrect
    [HttpGet("questions")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<AdminQuestionResponseDto>>> GetQuestions() =>
        Ok(await questions.GetAdminQuestionsAsync());
}
