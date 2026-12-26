using System.Net.Http.Headers;
using System.Net.Http.Json;
using EduEscape.Api.Data;
using EduEscape.Api.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MySql;

namespace EduEscape.Api.Tests.Integration;

/// <summary>
/// Starts the real API against a real, temporary MySQL 8 container (removed after the tests).
/// The development database is never touched.
/// </summary>
public class ApiFixture : IAsyncLifetime
{
    public const string AdminUser = "test-admin";
    public const string AdminPassword = "integration-test-only";
    public const string JwtKey = "integration-tests-signing-key-0123456789";

    private readonly MySqlContainer _db = new MySqlBuilder().WithImage("mysql:8.0").Build();
    public WebApplicationFactory<Program> App { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        App = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
            b.UseSetting("Seed:AdminUsername", AdminUser);
            b.UseSetting("Seed:AdminPassword", AdminPassword);
            b.UseSetting("Jwt:Key", JwtKey);
        });
        _ = App.Server;   // runs migrations + seeding
    }

    public async Task DisposeAsync()
    {
        await App.DisposeAsync();
        await _db.DisposeAsync();
    }

    public HttpClient Player() => App.CreateClient();

    public async Task<HttpClient> AdminAsync()
    {
        var client = App.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/admin/login", new { username = AdminUser, password = AdminPassword });
        var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    public async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        using var scope = App.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>A quiz submission built from the live content, with the given number of wrong answers.</summary>
    public async Task<List<AnswerDto>> AnswersAsync(int wrong = 0)
    {
        List<AnswerDto> answers = [];
        await WithDbAsync(async db =>
        {
            var questions = await db.Questions.AsNoTracking().Include(q => q.Options).OrderBy(q => q.Id).ToListAsync();
            answers = questions.Select((q, i) => new AnswerDto
            {
                QuestionId = q.Id,
                ContentVersion = q.ContentVersion,
                OptionId = q.Options.First(o => o.IsCorrect != i < wrong).Id
            }).ToList();
        });
        return answers;
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture>;
