using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;

namespace EduEscape.Api.Services;

public class QuestionService(IQuestionRepository repo) : IQuestionService
{
    private const int RequiredOptions = 4;

    // اللاعب: لا نُرجع isCorrect أبداً
    public async Task<List<QuestionResponseDto>> GetPlayerQuestionsAsync() =>
        (await repo.GetAllWithOptionsAsync())
            .Select(q => new QuestionResponseDto(
                q.Id, q.ComponentId, q.ContentVersion, q.QuestionText,
                q.Options.OrderBy(o => o.Id).Select(o => new OptionResponseDto(o.Id, o.OptionText)).ToList()))
            .ToList();

    public async Task<List<AdminQuestionResponseDto>> GetAdminQuestionsAsync() =>
        (await repo.GetAllWithOptionsAsync())
            .Select(q => new AdminQuestionResponseDto(
                q.Id, q.ComponentId, q.ContentVersion, q.QuestionText,
                q.Options.OrderBy(o => o.Id).Select(o => new AdminOptionResponseDto(o.Id, o.OptionText, o.IsCorrect)).ToList()))
            .ToList();

    public async Task<UpdateQuestionResponseDto> UpdateAsync(int id, UpdateQuestionDto dto)
    {
        var question = await repo.GetByIdWithOptionsAsync(id)
            ?? throw new NotFoundException($"Question {id} was not found.");

        // ---- قواعد BR-21 / NFR-14 ----
        if (string.IsNullOrWhiteSpace(dto.QuestionText))
            throw new ValidationAppException("EMPTY_FIELDS", "Question text cannot be empty.");
        if (dto.Options.Count != RequiredOptions || dto.Options.Any(o => o is null))
            throw new ValidationAppException("INVALID_OPTION_COUNT", "A question must have exactly four options.");
        if (dto.Options.Any(o => string.IsNullOrWhiteSpace(o.Text)))
            throw new ValidationAppException("EMPTY_FIELDS", "Option text cannot be empty.");
        if (dto.Options.Count(o => o.IsCorrect) != 1)
            throw new ValidationAppException("INVALID_CORRECT_ANSWER", "Exactly one option must be correct.");

        var ids = dto.Options.Select(o => o.OptionId).ToList();
        if (ids.Distinct().Count() != RequiredOptions || ids.Any(i => question.Options.All(o => o.Id != i)))
            throw new ValidationAppException("OPTION_MISMATCH", "Options must be the existing options of this question.");

        // ---- التحديث (كله في SaveChanges واحدة = Transaction واحدة) ----
        question.QuestionText = dto.QuestionText.Trim();
        foreach (var option in question.Options)
        {
            var src = dto.Options.First(o => o.OptionId == option.Id);
            option.OptionText = src.Text.Trim();
            option.IsCorrect = src.IsCorrect;
        }
        question.ContentVersion++;

        await repo.SaveChangesAsync();
        return new UpdateQuestionResponseDto(question.Id, question.ContentVersion, "Question updated successfully.");
    }
}
