using System.Security.Cryptography;
using Finlay.PharmaVigilance.Application.IServices;

namespace Finlay.PharmaVigilance.Application.Services;

/// <summary>
/// Short codes such as "K7M-4PQ": easy to copy and to dictate, without letters and digits that
/// look or sound alike. Reports registered before keep their longer number.
/// </summary>
public class NotificationNumberGenerator : INotificationNumberGenerator
{
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public string Generate()
    {
        var code = RandomNumberGenerator.GetString(Alphabet, 6);
        return $"{code[..3]}-{code[3..]}";
    }

    /// <summary>What a person may type: lower case, spaces or a missing dash.</summary>
    public static string Normalize(string typed)
    {
        var code = typed.Trim().ToUpperInvariant().Replace(" ", "");
        return code.Length == 6 && !code.Contains('-') ? $"{code[..3]}-{code[3..]}" : code;
    }
}
