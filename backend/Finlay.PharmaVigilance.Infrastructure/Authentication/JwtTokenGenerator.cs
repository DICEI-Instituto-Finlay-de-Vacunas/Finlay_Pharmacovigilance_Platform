using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Finlay.PharmaVigilance.Application.Common.Authentication;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Finlay.PharmaVigilance.Infrastructure.Authentication;

public class JwtTokenGenerator(JwtSettings settings, UserManager<User> users) : IJwtTokenGenerator
{
    public async Task<string> GenerateToken(User user, Guid sessionId)
    {
        var role = (await users.GetRolesAsync(user)).Single();
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            expires: DateTime.UtcNow.AddMinutes(settings.ExpiryMinutes),
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.GivenName, user.UserName!),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Sid, sessionId.ToString()),
                new Claim(ClaimTypes.Role, role)
            ],
            signingCredentials: new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
