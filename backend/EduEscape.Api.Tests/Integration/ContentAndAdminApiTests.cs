using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using EduEscape.Api.DTOs;
using EduEscape.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EduEscape.Api.Tests.Integration;

[Collection("api")]
public class ContentAndAdminApiTests(ApiFixture api)
{
    [Fact]
    public async Task Seeding_creates_the_required_content_and_a_bcrypt_admin() =>
        await api.WithDbAsync(async db =>
        {
            Assert.Equal(
                ["Router", "Switch", "Wireless Access Point", "Network Interface Card", "Ethernet Cable"],
                await db.Components.OrderBy(c => c.Id).Select(c => c.Name).ToListAsync());
            var questions = await db.Questions.Include(q => q.Options).ToListAsync();
            Assert.Equal(5, questions.Count);
            Assert.All(questions, q => { Assert.Equal(4, q.Options.Count); Assert.Single(q.Options, o => o.IsCorrect); });
            var admin = await db.Admins.SingleAsync();
            Assert.Matches(@"^\$2[aby]\$1[0-9]\$", admin.PasswordHash);   // NFR-09: bcrypt, cost >= 10
        });

    [Fact]
    public async Task Public_components_returns_five_complete_items()
    {
        var items = await api.Player().GetFromJsonAsync<List<ComponentResponseDto>>("/api/v1/components");
        Assert.Equal(5, items!.Count);
        Assert.All(items, c => Assert.False(string.IsNullOrWhiteSpace(c.Name + c.Description + c.Function)));
    }

    [Fact]
    public async Task Public_questions_never_expose_the_correct_answer()
    {
        var json = await api.Player().GetStringAsync("/api/v1/questions");
        Assert.Contains("questionText", json);
        Assert.DoesNotContain("correct", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Valid_login_returns_a_bearer_token()
    {
        var r = await api.Player().PostAsJsonAsync("/api/v1/admin/login",
            new { username = ApiFixture.AdminUser, password = ApiFixture.AdminPassword });
        var login = await r.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(("Bearer", 3600), (login!.TokenType, login.ExpiresIn));
        Assert.Equal(3, login.AccessToken.Split('.').Length);
    }

    [Theory]
    [InlineData(ApiFixture.AdminUser, "wrong", HttpStatusCode.Unauthorized)]
    [InlineData("nobody", ApiFixture.AdminPassword, HttpStatusCode.Unauthorized)]
    [InlineData("", "", HttpStatusCode.BadRequest)]
    public async Task Invalid_login_is_rejected(string username, string password, HttpStatusCode expected)
    {
        var r = await api.Player().PostAsJsonAsync("/api/v1/admin/login", new { username, password });
        Assert.Equal(expected, r.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/v1/admin/questions")]
    [InlineData("PUT", "/api/v1/components/1")]
    [InlineData("PUT", "/api/v1/questions/1")]
    public async Task Protected_endpoints_need_a_valid_admin_token(string method, string url)
    {
        async Task<HttpStatusCode> SendAsync(string? token)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), url);
            if (method == "PUT") request.Content = JsonContent.Create(new { description = "x", function = "x" });
            if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return (await api.Player().SendAsync(request)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(null));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync("not-a-token"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(Token("Admin", expired: true)));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(Token("Admin", key: new string('x', 40))));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(Token("Player")));
    }

    private static string Token(string role, bool expired = false, string key = ApiFixture.JwtKey) =>
        new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("EduEscapeVR", "EduEscapeVR-Clients",
            [new Claim(ClaimTypes.Role, role)], DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(expired ? -1 : 1),
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)));

    [Fact]
    public async Task Admin_component_update_is_visible_to_the_player()
    {
        var admin = await api.AdminAsync();
        var before = (await api.Player().GetFromJsonAsync<List<ComponentResponseDto>>("/api/v1/components"))![0];
        var put = await admin.PutAsJsonAsync($"/api/v1/components/{before.ComponentId}", new { description = " Updated ", function = before.Function });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var after = (await api.Player().GetFromJsonAsync<List<ComponentResponseDto>>("/api/v1/components"))![0];
        Assert.Equal(before with { Description = "Updated" }, after);

        await admin.PutAsJsonAsync($"/api/v1/components/{before.ComponentId}", new { description = before.Description, function = before.Function });
    }

    [Fact]
    public async Task Invalid_component_updates_are_rejected()
    {
        var admin = await api.AdminAsync();
        async Task<HttpStatusCode> PutAsync(int id, string text) =>
            (await admin.PutAsJsonAsync($"/api/v1/components/{id}", new { description = text, function = "x" })).StatusCode;

        Assert.Equal(HttpStatusCode.BadRequest, await PutAsync(1, "   "));
        Assert.Equal(HttpStatusCode.BadRequest, await PutAsync(1, new string('x', 2001)));
        Assert.Equal(HttpStatusCode.NotFound, await PutAsync(999, "x"));
    }

    [Fact]
    public async Task Question_update_changes_the_version_and_makes_an_open_quiz_stale()
    {
        var admin = await api.AdminAsync();
        var openQuiz = await api.AnswersAsync();
        var q = (await admin.GetFromJsonAsync<List<AdminQuestionResponseDto>>("/api/v1/admin/questions"))![0];

        var put = await admin.PutAsJsonAsync($"/api/v1/questions/{q.QuestionId}", new { q.QuestionText, q.Options });
        Assert.Equal(q.ContentVersion + 1, (await put.Content.ReadFromJsonAsync<UpdateQuestionResponseDto>())!.ContentVersion);

        var submit = await api.Player().PostAsJsonAsync("/api/v1/quiz/evaluate", new { answers = openQuiz });
        Assert.Equal(HttpStatusCode.Conflict, submit.StatusCode);
    }

    [Fact]
    public async Task Question_update_with_two_correct_answers_is_rejected()
    {
        var admin = await api.AdminAsync();
        var q = (await admin.GetFromJsonAsync<List<AdminQuestionResponseDto>>("/api/v1/admin/questions"))![1];
        var options = q.Options.Select(o => o with { IsCorrect = true });
        var r = await admin.PutAsJsonAsync($"/api/v1/questions/{q.QuestionId}", new { q.QuestionText, options });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Theory]   // BR-20: content can be updated but never added or deleted through the API
    [InlineData("POST", "/api/v1/components")]
    [InlineData("DELETE", "/api/v1/components/1")]
    [InlineData("POST", "/api/v1/questions")]
    [InlineData("DELETE", "/api/v1/questions/1")]
    public async Task Adding_and_deleting_content_is_not_offered(string method, string url)
    {
        var r = await (await api.AdminAsync()).SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, r.StatusCode);
    }

    [Fact]
    public async Task Database_crud_lifecycle()   // Phase 3: insert, retrieve, update, delete
    {
        var id = 0;
        await api.WithDbAsync(async db =>
        {
            var admin = new Admin { Username = "crud", PasswordHash = "x" };
            db.Admins.Add(admin); await db.SaveChangesAsync(); id = admin.Id;
        });
        await api.WithDbAsync(async db =>
        {
            var admin = await db.Admins.SingleAsync(a => a.Id == id);
            Assert.Equal("crud", admin.Username);
            admin.Username = "crud2"; await db.SaveChangesAsync();
        });
        await api.WithDbAsync(async db =>
        {
            var admin = await db.Admins.SingleAsync(a => a.Username == "crud2");
            db.Admins.Remove(admin); await db.SaveChangesAsync();
        });
        await api.WithDbAsync(async db => Assert.False(await db.Admins.AnyAsync(a => a.Id == id)));
    }

    [Fact]
    public async Task Database_crud_lifecycle_of_a_device_with_its_question()   // the same for the core entities
    {
        var id = 0;
        await api.WithDbAsync(async db =>                                       // insert
        {
            var hub = new Component { Name = "Hub", Description = "d", Function = "f" };
            var question = new Question
            {
                QuestionText = "What is a hub?",
                ContentVersion = 1,
                Component = hub,
                Options = Enumerable.Range(1, 4).Select(i => new Option { OptionText = $"o{i}", IsCorrect = i == 1 }).ToList()
            };
            db.Add(question); await db.SaveChangesAsync(); id = question.Id;
        });
        await api.WithDbAsync(async db =>                                       // retrieve and update
        {
            var question = await db.Questions.Include(q => q.Options).Include(q => q.Component).SingleAsync(q => q.Id == id);
            Assert.Equal(("Hub", 4), (question.Component!.Name, question.Options.Count));
            question.QuestionText = "Changed"; question.Component.Description = "changed"; await db.SaveChangesAsync();
        });
        await api.WithDbAsync(async db =>                                       // retrieve again and delete
        {
            var question = await db.Questions.Include(q => q.Component).Include(q => q.Options).SingleAsync(q => q.Id == id);
            Assert.Equal(("Changed", "changed"), (question.QuestionText, question.Component!.Description));
            db.RemoveRange(question.Options); db.Remove(question); db.Remove(question.Component); await db.SaveChangesAsync();
        });
        await api.WithDbAsync(async db =>
        {
            Assert.Equal((5, 5, 20), (await db.Components.CountAsync(), await db.Questions.CountAsync(), await db.Options.CountAsync()));
            Assert.False(await db.Questions.AnyAsync(q => q.Id == id));
        });
    }
}
