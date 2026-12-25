using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduEscape.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace EduEscape.Api.Tests.Integration;

[Collection("api")]
public class QuizApiTests(ApiFixture api)
{
    private Task<HttpResponseMessage> SubmitAsync(List<AnswerDto> answers) =>
        api.Player().PostAsJsonAsync("/api/v1/quiz/evaluate", new { answers });   // no admin token (TC08)

    private static async Task AssertErrorAsync(HttpResponseMessage r, HttpStatusCode status, string code)
    {
        Assert.Equal(status, r.StatusCode);
        var body = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, body.GetProperty("error").GetProperty("code").GetString());
    }

    [Theory]
    [InlineData(0, 5, true)]    // TC01, TC08
    [InlineData(1, 4, false)]   // TC02
    [InlineData(5, 0, false)]   // TC03
    public async Task Complete_submission_returns_score(int wrong, int score, bool passed)
    {
        var r = await SubmitAsync(await api.AnswersAsync(wrong));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(new EvaluateQuizResponseDto(score, 5, passed), await r.Content.ReadFromJsonAsync<EvaluateQuizResponseDto>());
    }

    [Fact]
    public async Task TC04_incomplete_submission_is_rejected()
    {
        var a = await api.AnswersAsync(); a.RemoveAt(4);
        await AssertErrorAsync(await SubmitAsync(a), HttpStatusCode.BadRequest, "INVALID_ANSWER_COUNT");
    }

    [Fact]
    public async Task TC05_option_of_another_question_is_rejected()
    {
        var a = await api.AnswersAsync(); a[0].OptionId = a[1].OptionId;
        await AssertErrorAsync(await SubmitAsync(a), HttpStatusCode.BadRequest, "INVALID_OPTION");
    }

    [Fact]
    public async Task TC06_duplicate_question_is_rejected()
    {
        var a = await api.AnswersAsync(); a[0] = a[1];
        await AssertErrorAsync(await SubmitAsync(a), HttpStatusCode.BadRequest, "DUPLICATE_QUESTION");
    }

    [Fact]
    public async Task TC07_stale_version_is_a_conflict()
    {
        var a = await api.AnswersAsync(); a[0].ContentVersion--;
        await AssertErrorAsync(await SubmitAsync(a), HttpStatusCode.Conflict, "QUIZ_CONTENT_CHANGED");
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"answers\":null}")]
    [InlineData("{\"answers\":[null,null,null,null,null]}")]
    [InlineData("not json")]
    public async Task Malformed_body_is_a_400_and_never_a_500(string body)
    {
        var r = await api.Player().PostAsync("/api/v1/quiz/evaluate", new StringContent(body, null, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Database_has_only_the_four_documented_tables_so_results_cannot_be_stored() =>   // BR-16, NFR-11
        await api.WithDbAsync(async db =>
        {
            var tables = await db.Database.SqlQueryRaw<string>(
                "SELECT TABLE_NAME AS Value FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE()").ToListAsync();
            Assert.Equal(["Admins", "Components", "Options", "Questions", "__EFMigrationsHistory"],
                tables.Order(StringComparer.Ordinal));
        });
}
