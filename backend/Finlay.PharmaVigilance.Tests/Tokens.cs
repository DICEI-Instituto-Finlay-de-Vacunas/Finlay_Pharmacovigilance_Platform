using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>Access tokens made by hand, to change one thing at a time.</summary>
public static class Tokens
{
    public static string Create(Guid userId, string userName, string role, Guid session, int minutes = 5,
        string secret = ApiFixture.JwtSecret, string issuer = "finlay-pharmacovigilance")
    {
        var expires = DateTime.UtcNow.AddMinutes(minutes);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer, "finlay-pharmacovigilance",
            [new("sub", userId.ToString()), new("given_name", userName), new("sid", session.ToString()), new(ClaimTypes.Role, role)],
            notBefore: expires.AddMinutes(-60), expires: expires,
            signingCredentials: new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256)));
    }

    public static string Unsigned(string token) =>
        WebEncoders.Base64UrlEncode("""{"alg":"none","typ":"JWT"}"""u8.ToArray()) + "." + token.Split('.')[1] + ".";
}
