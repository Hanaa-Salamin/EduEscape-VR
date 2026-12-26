using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using EduEscape.Api.Services;
using Moq;

namespace EduEscape.Api.Tests.Unit;

/// <summary>Business rules of the quiz, tested without a database (the repository is mocked).</summary>
public class QuizServiceTests
{
    // Question q (1..5) has options q*10+1 .. q*10+4; option q*10+2 is the correct one.
    private static List<Question> Questions() => Enumerable.Range(1, 5).Select(q => new Question
    {
        Id = q,
        ComponentId = q,
        ContentVersion = 3,
        QuestionText = $"Question {q}",
        Options = Enumerable.Range(1, 4).Select(o => new Option
        { Id = q * 10 + o, QuestionId = q, OptionText = $"Option {o}", IsCorrect = o == 2 }).ToList()
    }).ToList();

    private static EvaluateQuizRequestDto Request(int wrongAnswers = 0) => new()
    {
        Answers = Enumerable.Range(1, 5).Select(q => new AnswerDto
        { QuestionId = q, OptionId = q * 10 + (q <= wrongAnswers ? 1 : 2), ContentVersion = 3 }).ToList()
    };

    private static QuizService Service()
    {
        var repo = new Mock<IQuestionRepository>(MockBehavior.Strict);   // Strict: SaveChanges would fail the test
        repo.Setup(r => r.GetAllWithOptionsAsync()).ReturnsAsync(Questions());
        return new QuizService(repo.Object, new AllCorrectPassPolicy());
    }

    [Theory]
    [InlineData(0, 5, true)]
    [InlineData(1, 4, false)]
    [InlineData(3, 2, false)]
    [InlineData(5, 0, false)]
    public async Task Score_counts_correct_answers_and_only_5_of_5_passes(int wrong, int score, bool passed)
    {
        var result = await Service().EvaluateAsync(Request(wrong));
        Assert.Equal(new EvaluateQuizResponseDto(score, 5, passed), result);
    }

    [Fact]
    public Task Missing_answer_is_rejected() =>
        AssertRejected<ValidationAppException>("INVALID_ANSWER_COUNT", r => r.Answers.RemoveAt(0));

    [Fact]
    public Task Null_answer_is_rejected() =>
        AssertRejected<ValidationAppException>("INVALID_ANSWER_COUNT", r => r.Answers[0] = null!);

    [Fact]
    public Task Same_question_twice_is_rejected() =>
        AssertRejected<ValidationAppException>("DUPLICATE_QUESTION", r => r.Answers[0].QuestionId = 2);

    [Fact]
    public Task Unknown_question_is_rejected() =>
        AssertRejected<ValidationAppException>("UNKNOWN_QUESTION", r => r.Answers[0].QuestionId = 99);

    [Fact]
    public Task Option_of_another_question_is_rejected() =>
        AssertRejected<ValidationAppException>("INVALID_OPTION", r => r.Answers[0].OptionId = 22);

    [Fact]
    public Task Old_content_version_is_a_conflict() =>
        AssertRejected<ConflictAppException>("QUIZ_CONTENT_CHANGED", r => r.Answers[0].ContentVersion = 2);

    private static async Task AssertRejected<T>(string code, Action<EvaluateQuizRequestDto> change) where T : AppException
    {
        var request = Request();
        change(request);
        var ex = await Assert.ThrowsAsync<T>(() => Service().EvaluateAsync(request));
        Assert.Equal(code, ex.Code);
    }
}
