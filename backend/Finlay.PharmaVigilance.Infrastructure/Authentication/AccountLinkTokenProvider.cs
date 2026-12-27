using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Finlay.PharmaVigilance.Infrastructure.Authentication;

/// <summary>
/// Signs the links to activate or recover an account. Unlike the ones of ASP.NET, they still work
/// after the server restarts or is updated. Setting a password changes the security stamp of the
/// account, so each link works only once.
/// </summary>
public class AccountLinkTokenProvider(JwtSettings settings) : IUserTwoFactorTokenProvider<User>
{
    public const string Name = "AccountLink";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private readonly byte[] _key = HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(settings.Secret), 32, info: "account links"u8.ToArray());

    public Task<string> GenerateAsync(string purpose, UserManager<User> manager, User user)
    {
        var token = new byte[8 + 32];
        BinaryPrimitives.WriteInt64BigEndian(token, DateTimeOffset.UtcNow.Add(Lifetime).ToUnixTimeSeconds());
        Sign(purpose, user, token.AsSpan(0, 8)).CopyTo(token, 8);
        return Task.FromResult(WebEncoders.Base64UrlEncode(token));
    }

    public Task<bool> ValidateAsync(string purpose, string token, UserManager<User> manager, User user)
    {
        byte[] bytes;
        try { bytes = WebEncoders.Base64UrlDecode(token); }
        catch (FormatException) { return Task.FromResult(false); }

        return Task.FromResult(bytes.Length == 40
            && CryptographicOperations.FixedTimeEquals(bytes.AsSpan(8), Sign(purpose, user, bytes.AsSpan(0, 8)))
            && DateTimeOffset.UtcNow.ToUnixTimeSeconds() < BinaryPrimitives.ReadInt64BigEndian(bytes));
    }

    public Task<bool> CanGenerateTwoFactorTokenAsync(UserManager<User> manager, User user) => Task.FromResult(false);

    private byte[] Sign(string purpose, User user, ReadOnlySpan<byte> expires) =>
        HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{purpose}|{user.Id}|{user.SecurityStamp}|{Convert.ToHexString(expires)}"));
}
