using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using EduEscape.Api.Services;
using Moq;

namespace EduEscape.Api.Tests.Unit;

/// <summary>Administrator login without a database: repository and token service are mocked.</summary>
public class AuthServiceTests
{
    private readonly Mock<IAdminRepository> _admins = new();
    private readonly Mock<IJwtTokenService> _jwt = new(MockBehavior.Strict);   // Strict: an unexpected token fails the test
    private readonly Admin _admin = new() { Id = 1, Username = "teacher", PasswordHash = BCrypt.Net.BCrypt.HashPassword("right", 4) };

    public AuthServiceTests() => _admins.Setup(r => r.GetByUsernameAsync("teacher")).ReturnsAsync(_admin);

    private Task<LoginResponseDto> LoginAsync(string username, string password) =>
        new AuthService(_admins.Object, _jwt.Object).LoginAsync(new AdminLoginDto { Username = username, Password = password });

    [Fact]
    public async Task Correct_password_returns_the_token_of_that_admin()
    {
        _jwt.Setup(j => j.Generate(_admin)).Returns(("token", 3600));
        Assert.Equal(new LoginResponseDto("token", "Bearer", 3600), await LoginAsync("teacher", "right"));
    }

    [Theory]
    [InlineData("teacher", "wrong")]
    [InlineData("teacher", "RIGHT")]
    [InlineData("nobody", "right")]
    public async Task Wrong_name_or_password_gives_the_same_error_and_no_token(string username, string password)
    {
        var ex = await Assert.ThrowsAsync<UnauthorizedAppException>(() => LoginAsync(username, password));
        Assert.Equal(("INVALID_CREDENTIALS", "Invalid username or password."), (ex.Code, ex.Message));
    }
}
