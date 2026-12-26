using EduEscape.Api.Documentation;
using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Produces("application/json")]
[Route("api/v1/questions")]
public class QuestionsController(IQuestionService service) : ControllerBase
{
    // API-02 (Public) - بدون isCorrect
    /// <summary>API-02: the five quiz questions, without the correct answers</summary>
    /// <response code="200">Each question with four options and its contentVersion</response>
    [HttpGet]
    [ProducesResponseType(200)]

    public async Task<ActionResult<List<QuestionResponseDto>>> GetAll() => Ok(await service.GetPlayerQuestionsAsync());

    // API-07 (Admin)
    /// <summary>API-07: change a question and its four options</summary>
    /// <remarks>Send the four existing optionIds, exactly one with isCorrect = true. contentVersion rises by one.</remarks>
    /// <response code="200">Saved, with the new contentVersion</response>
    /// <response code="400">EMPTY_FIELDS, INVALID_OPTION_COUNT, INVALID_CORRECT_ANSWER, OPTION_MISMATCH or VALIDATION_ERROR</response>
    /// <response code="404">No question has this id: NOT_FOUND</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType<ErrorResponse>(400)]
    [ProducesResponseType<ErrorResponse>(404)]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UpdateQuestionResponseDto>> Update(int id, UpdateQuestionDto dto) =>
        Ok(await service.UpdateAsync(id, dto));
}
