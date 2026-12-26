using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace EduEscape.E2E.Tests;

/// <summary>
/// The whole way of the data: administrator's browser > API with JWT > MySQL > what the player and the page read back.
/// Uses the installed Chrome. Settings: E2E_BASE_URL, E2E_ADMIN_USERNAME, E2E_ADMIN_PASSWORD, E2E_BROWSER (chrome or msedge).
/// </summary>
public class AdminToPlayerTests : IAsyncLifetime
{
    private static readonly string BaseUrl = Setting("E2E_BASE_URL").TrimEnd('/');
    private readonly HttpClient _player = new() { BaseAddress = new Uri(BaseUrl) };
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IPage _page = null!;

    private static string Setting(string name, string? fallback = null) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value
        : fallback ?? throw new InvalidOperationException($"Set the environment variable {name}.");

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Channel = Setting("E2E_BROWSER", "chrome") });
        _page = await _browser.NewPageAsync(new() { BaseURL = BaseUrl });
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        _playwright.Dispose();
        _player.Dispose();
    }

    private async Task LoginAsync(string password)
    {
        await _page.GotoAsync("/");
        await _page.FillAsync("#username", Setting("E2E_ADMIN_USERNAME", "admin"));
        await _page.FillAsync("#password", password);
        await _page.ClickAsync("#loginButton");
    }

    private async Task<ILocator> OpenRouterAsync()
    {
        await _page.ClickAsync("[data-section=components]");
        var card = _page.Locator("#componentsList form").Filter(new() { HasText = "Router" }).First;
        await Expect(card.Locator(".description")).ToBeVisibleAsync();
        return card;
    }

    private async Task<string> RouterDescriptionForPlayerAsync() =>
        (await _player.GetFromJsonAsync<JsonElement>("/api/v1/components"))[0].GetProperty("description").GetString()!;

    private async Task SaveAsync(ILocator card, string description)
    {
        await card.Locator(".description").FillAsync(description);
        await card.Locator("button[type=submit]").ClickAsync();
        await Expect(_page.Locator("#dashboardMessage")).ToHaveTextAsync("Router updated successfully.");
    }

    [Fact]
    public async Task Admin_edit_is_stored_and_reaches_the_player()
    {
        var original = await RouterDescriptionForPlayerAsync();
        var changed = $"E2E test {Guid.NewGuid():N}";

        await LoginAsync(Setting("E2E_ADMIN_PASSWORD"));
        await _page.WaitForURLAsync("**/dashboard.html");
        await SaveAsync(await OpenRouterAsync(), changed);
        try
        {
            Assert.Equal(changed, await RouterDescriptionForPlayerAsync());   // the VR game reads this
            await _page.ReloadAsync();                                        // a new page gets it from the database
            await Expect((await OpenRouterAsync()).Locator(".description")).ToHaveValueAsync(changed);
        }
        finally
        {
            await SaveAsync(await OpenRouterAsync(), original);
        }
        Assert.Equal(original, await RouterDescriptionForPlayerAsync());
    }

    [Fact]
    public async Task Wrong_password_and_missing_login_are_refused()
    {
        await LoginAsync("wrong-password");
        await Expect(_page.Locator("#loginMessage")).ToHaveTextAsync("Invalid username or password.");

        await _page.GotoAsync("/dashboard.html");
        await _page.WaitForURLAsync("**/index.html*");

        Assert.Equal(HttpStatusCode.Unauthorized, (await _player.GetAsync("/api/v1/admin/questions")).StatusCode);
    }
}
