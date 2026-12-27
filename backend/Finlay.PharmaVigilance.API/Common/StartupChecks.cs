using Finlay.PharmaVigilance.Application.Common;
using MySqlConnector;

namespace Finlay.PharmaVigilance.Api.Common;

/// <summary>
/// Outside development the server does not start with keys missing, weak or copied from an example.
/// The messages say which variable is wrong, never its value.
/// </summary>
public static class StartupChecks
{
    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment())
            return;

        var problems = new List<string>();
        void Check(bool wrong, string problem) { if (wrong) problems.Add(problem); }

        var secret = configuration["JwtSettings:Secret"] ?? "";
        Check(secret.Length < 32 || secret.Distinct().Count() < 10 || PublishedValues.Contains(secret),
            "JwtSettings__Secret: falta, es corta o es una clave de ejemplo. Cree otra con: openssl rand -hex 48");

        var (aes, blind) = (configuration["Encryption:AesKey"] ?? "", configuration["Encryption:BlindIndexKey"] ?? "");
        foreach (var (name, value) in new[] { ("Encryption__AesKey", aes), ("Encryption__BlindIndexKey", blind) })
            Check(!IsStrongKey(value), $"{name}: falta, no tiene 32 bytes en base64 o es una clave de ejemplo. Cree otra con: openssl rand -base64 32");
        Check(aes.Length > 0 && aes == blind, "Encryption__AesKey y Encryption__BlindIndexKey tienen que ser distintas.");

        try
        {
            var database = new MySqlConnectionStringBuilder(configuration.GetConnectionString("AppDbConnectionString"));
            Check(string.IsNullOrEmpty(database.Server), "ConnectionStrings__AppDbConnectionString: falta.");
            Check(string.IsNullOrEmpty(database.Password) || PublishedValues.Contains(database.Password),
                "ConnectionStrings__AppDbConnectionString: la contraseña de la base falta o es de ejemplo.");
            Check(database.SslMode == MySqlSslMode.None && !IsPrivateName(database.Server),
                "ConnectionStrings__AppDbConnectionString: la base está en otro sitio y la conexión va sin cifrar (SslMode=None).");
        }
        catch (ArgumentException)
        {
            problems.Add("ConnectionStrings__AppDbConnectionString: no se entiende.");
        }

        if (configuration.GetValue<bool>("Demo:Seed"))
            Check(PublishedValues.Contains(configuration["Demo:Password"]), "Demo__Password: es la contraseña de ejemplo. Ponga otra.");

        Check(Uri.TryCreate(configuration["Frontend:BaseUrl"], UriKind.Absolute, out var site) && site.Scheme != Uri.UriSchemeHttps && !site.IsLoopback,
            "Frontend__BaseUrl: tiene que empezar por https://. Los datos no pueden viajar sin cifrar.");

        if (problems.Count > 0)
            throw new InvalidOperationException("El servidor no arranca hasta corregir la configuración:\n - " + string.Join("\n - ", problems));
    }

    private static bool IsStrongKey(string value)
    {
        var bytes = new byte[48];
        return Convert.TryFromBase64String(value, bytes, out var length) && length == 32
            && bytes[..32].Distinct().Count() > 8 && !PublishedValues.Contains(value);
    }

    /// <summary>The same machine or a container next to this one ("mysql").</summary>
    private static bool IsPrivateName(string server) => server is "localhost" or "127.0.0.1" or "::1" || !server.Contains('.');
}
