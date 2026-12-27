using System.Security.Cryptography;
using System.Text;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.Extensions.Options;

namespace Finlay.PharmaVigilance.Infrastructure.Encryption;

/// <summary>
/// Encrypts single fields before they reach the database (AES-256-GCM: a changed value is noticed).
/// What is encrypted and why: docs/seguridad/datos-y-rastro.md
/// </summary>
public class EncryptionService : IEncryptionService
{
    /// <summary>Start of every encrypted value; whatever does not have it is from before.</summary>
    public const string Mark = "c1:";
    private const int NonceSize = 12, TagSize = 16;

    private readonly byte[] _oldKey, _key, _indexKey;

    public EncryptionService(IOptions<EncryptionOptions> options)
    {
        _oldKey = Convert.FromBase64String(options.Value.AesKey);
        _indexKey = Convert.FromBase64String(options.Value.BlindIndexKey);
        _key = HKDF.DeriveKey(HashAlgorithmName.SHA256, _oldKey, 32, info: "fields"u8.ToArray());
        KeyId = Convert.ToHexString(HMACSHA256.HashData(_key, "id"u8), 0, 4);
    }

    /// <summary>Tells one key from another without revealing it.</summary>
    public string KeyId { get; }

    public string Encrypt(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;
        var text = Encoding.UTF8.GetBytes(value);
        var output = new byte[NonceSize + TagSize + text.Length];
        RandomNumberGenerator.Fill(output.AsSpan(0, NonceSize));
        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(output.AsSpan(0, NonceSize), text, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize));
        return Mark + Convert.ToBase64String(output);
    }

    public string Decrypt(string value)
    {
        if (string.IsNullOrEmpty(value) || !value.StartsWith(Mark, StringComparison.Ordinal))
            return value;
        var input = Convert.FromBase64String(value[Mark.Length..]);
        var text = new byte[input.Length - NonceSize - TagSize];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(input.AsSpan(0, NonceSize), input.AsSpan(NonceSize + TagSize), input.AsSpan(NonceSize, TagSize), text);
        return Encoding.UTF8.GetString(text);
    }

    /// <summary>Lets two equal values be found without decrypting them.</summary>
    public string CreateBlindIndex(string value) => string.IsNullOrEmpty(value)
        ? value : Convert.ToHexString(HMACSHA256.HashData(_indexKey, Encoding.UTF8.GetBytes(value)));

    // ---- Format of versions before 2027 (AES-CBC, only the identity number of the reporter) ----

    public string DecryptOld(string value)
    {
        var input = Convert.FromBase64String(value);
        using var aes = Aes.Create();
        aes.Key = _oldKey;
        return Encoding.UTF8.GetString(aes.DecryptCbc(input.AsSpan(16), input.AsSpan(0, 16)));
    }

    public string EncryptOld(string value)
    {
        using var aes = Aes.Create();
        aes.Key = _oldKey;
        aes.GenerateIV();
        return Convert.ToBase64String([.. aes.IV, .. aes.EncryptCbc(Encoding.UTF8.GetBytes(value), aes.IV)]);
    }
}
