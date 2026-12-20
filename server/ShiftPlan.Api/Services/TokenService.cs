using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class TokenService(IConfiguration configuration) : ITokenService
{
    public LoginResponse CreateToken(User user)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddHours(8);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JWT_KEY"]!));
        var token = new JwtSecurityToken(
            issuer: "ShiftPlan",
            audience: "ShiftPlan",
            claims:
            [
                new Claim("sub", user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim("role", user.Role.ToString())
            ],
            notBefore: now,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        var tokenText = new JwtSecurityTokenHandler().WriteToken(token);
        var userResponse = new LoginUserResponse(user.Id, user.Code, user.FullName, user.Role);

        return new LoginResponse(tokenText, expiresAt, userResponse);
    }
}
