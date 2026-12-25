using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace EduEscape.Api.Services;

public class JwtTokenService(IConfiguration config) : IJwtTokenService
{
    public (string Token, int ExpiresInSeconds) Generate(Admin admin)
    {
        var jwt = config.GetSection("Jwt");
        var minutes = int.Parse(jwt["ExpiresMinutes"] ?? "60");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, admin.Id.ToString()),
            new Claim(ClaimTypes.Name, admin.Username),
            new Claim(ClaimTypes.Role, "Admin")
        };

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), minutes * 60);
    }
}
