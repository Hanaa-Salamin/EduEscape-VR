using System.ComponentModel.DataAnnotations;

namespace EduEscape.Api.DTOs;

public class AdminLoginDto
{
    [Required, MaxLength(50)] public string Username { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public record LoginResponseDto(string AccessToken, string TokenType, int ExpiresIn);
