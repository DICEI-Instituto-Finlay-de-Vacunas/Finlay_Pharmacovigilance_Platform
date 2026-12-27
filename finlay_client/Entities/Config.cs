/// <summary>
/// Read from the environment or from a .env file (never committed):
///   API_BASE_URL    server to fill; only this computer unless said otherwise
///   SEED_PASSWORD   password of the invented accounts; there is no default
/// </summary>
public static class Config
{
    public static string ApiBaseUrl => Read("API_BASE_URL") ?? "http://localhost:5137";

    public static string SeedPassword => Read("SEED_PASSWORD")
        ?? throw new InvalidOperationException("Set SEED_PASSWORD, in the environment or in .env, before filling a database.");

    private static string? Read(string name) =>
        Environment.GetEnvironmentVariable(name) ?? new[] { AppDomain.CurrentDomain.BaseDirectory, Environment.CurrentDirectory }
            .Select(folder => Path.Combine(folder, ".env"))
            .Where(File.Exists)
            .SelectMany(File.ReadAllLines)
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))?[(name.Length + 1)..].Trim();
}
