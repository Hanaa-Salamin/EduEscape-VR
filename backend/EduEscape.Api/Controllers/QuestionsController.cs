using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Route("api/v1/questions")]
public class QuestionsController(IQuestionService service) : ControllerBase
{
    // API-02 (Public) - بدون isCorrect
    [HttpGet]
    public async Task<ActionResult<List<QuestionResponseDto>>> GetAll() => Ok(await service.GetPlayerQuestionsAsync());

    // API-07 (Admin)
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UpdateQuestionResponseDto>> Update(int id, UpdateQuestionDto dto) =>
        Ok(await service.UpdateAsync(id, dto));
}
