using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using EduEscape.Api.Services;
using Moq;

namespace EduEscape.Api.Tests.Unit;

/// <summary>BR-21 / NFR-14: four options and exactly one correct answer.</summary>
public class QuestionServiceTests
{
    private readonly Question _question = new()
    {
        Id = 1,
        ContentVersion = 1,
        QuestionText = "Old",
        Options = Enumerable.Range(1, 4).Select(i => new Option { Id = i, OptionText = $"Old {i}", IsCorrect = i == 1 }).ToList()
    };
    private readonly Mock<IQuestionRepository> _repo = new();
    private readonly QuestionService _service;

    public QuestionServiceTests()
    {
        _repo.Setup(r => r.GetByIdWithOptionsAsync(1)).ReturnsAsync(_question);
        _service = new QuestionService(_repo.Object);
    }

    private static UpdateQuestionDto Dto(int correct = 3) => new()
    {
        QuestionText = " New ",
        Options = Enumerable.Range(1, 4).Select(i => new UpdateOptionDto { OptionId = i, Text = $"New {i}", IsCorrect = i == correct }).ToList()
    };

    [Fact]
    public async Task Valid_update_is_saved_and_increments_the_version()
    {
        var result = await _service.UpdateAsync(1, Dto());

        Assert.Equal(2, result.ContentVersion);
        Assert.Equal("New", _question.QuestionText);
        Assert.Equal(3, Assert.Single(_question.Options, o => o.IsCorrect).Id);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    public static TheoryData<string, Action<UpdateQuestionDto>> InvalidUpdates => new()
    {
        { "EMPTY_FIELDS", d => d.QuestionText = "  " },
        { "EMPTY_FIELDS", d => d.Options[0].Text = " " },
        { "INVALID_OPTION_COUNT", d => d.Options.RemoveAt(3) },
        { "INVALID_OPTION_COUNT", d => d.Options[0] = null! },
        { "INVALID_CORRECT_ANSWER", d => d.Options[0].IsCorrect = true },
        { "INVALID_CORRECT_ANSWER", d => d.Options[2].IsCorrect = false },
        { "OPTION_MISMATCH", d => d.Options[0].OptionId = 99 },
        { "OPTION_MISMATCH", d => d.Options[0].OptionId = 2 },
    };

    [Theory, MemberData(nameof(InvalidUpdates), DisableDiscoveryEnumeration = true)]
    public async Task Invalid_update_is_rejected_and_nothing_is_saved(string code, Action<UpdateQuestionDto> change)
    {
        var dto = Dto();
        change(dto);
        var ex = await Assert.ThrowsAsync<ValidationAppException>(() => _service.UpdateAsync(1, dto));
        Assert.Equal(code, ex.Code);
        Assert.Equal("Old", _question.QuestionText);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public Task Unknown_question_is_not_found() =>
        Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(2, Dto()));
}
