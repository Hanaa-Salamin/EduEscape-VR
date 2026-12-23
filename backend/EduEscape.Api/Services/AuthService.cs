using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;

namespace EduEscape.Api.Services;

public class AuthService(IAdminRepository admins, IJwtTokenService jwt) : IAuthService
{
    public async Task<LoginResponseDto> LoginAsync(AdminLoginDto dto)
    {
        var admin = await admins.GetByUsernameAsync(dto.Username);

        // نفس الرسالة في الحالتين حتى لا نكشف إن كان اسم المستخدم موجوداً
        if (admin is null || !BCrypt.Net.BCrypt.Verify(dto.Password, admin.PasswordHash))
            throw new UnauthorizedAppException("INVALID_CREDENTIALS", "Invalid username or password.");

        var (token, expiresIn) = jwt.Generate(admin);
        return new LoginResponseDto(token, "Bearer", expiresIn);
    }
}
