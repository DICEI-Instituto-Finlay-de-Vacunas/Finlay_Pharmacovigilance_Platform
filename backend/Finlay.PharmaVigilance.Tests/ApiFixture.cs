using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Finlay.PharmaVigilance.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MySql;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>
/// Starts the real API against a real, empty MySQL with the invented demo accounts.
/// Uses a throwaway Docker container, or the server in TEST_MYSQL
/// (e.g. "server=127.0.0.1;port=3307;uid=root;pwd=ficticia;") with a new database per run.
/// </summary>
public class ApiFixture : IAsyncLifetime
{
    public const string Password = "Solo-Pruebas-2027!";
    public const string JwtSecret = "clave-ficticia-solo-para-pruebas-0123456789-abcdef";

    private readonly ConcurrentDictionary<string, string> _tokens = new();
    private MySqlContainer? _container;
    private string _connectionString = "";

    public WebApplicationFactory<Program> App { get; private set; } = null!;

    /// <summary>What a group of tests needs different from the first start.</summary>
    protected virtual IDictionary<string, string>? Settings => null;

    public async Task InitializeAsync()
    {
        var database = "finlay_test_" + Guid.NewGuid().ToString("N")[..12];
        var server = Environment.GetEnvironmentVariable("TEST_MYSQL");

        if (string.IsNullOrWhiteSpace(server))
        {
            _container = new MySqlBuilder("mysql:8.4").WithDatabase(database).WithUsername("root").WithPassword("ficticia").Build();
            await _container.StartAsync();
            _connectionString = _container.GetConnectionString();
        }
        else
        {
            _connectionString = server.TrimEnd(';') + $";database={database};";
        }

        App = CreateApp(Settings);
        _ = App.Services;
    }

    /// <summary>Another instance of the API over the same database (used to simulate restarts).</summary>
    public WebApplicationFactory<Program> CreateApp(
        IDictionary<string, string>? extra = null, Action<IServiceCollection>? services = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:AppDbConnectionString", _connectionString);
            builder.UseSetting("JwtSettings:Secret", JwtSecret);
            builder.UseSetting("Encryption:AesKey", Convert.ToBase64String(new byte[32]));
            builder.UseSetting("Encryption:BlindIndexKey", Convert.ToBase64String(Enumerable.Repeat((byte)1, 32).ToArray()));
            foreach (var limit in new[] { "Abuse:ReportsPerHour", "Abuse:AllReportsPerHour", "Abuse:LoginsPerQuarter", "Abuse:LookupsPerQuarter", "Abuse:LinksPerHour",
                "Limits:PerUserPerMinute", "Limits:PerAddressPerMinute", "Limits:AccountsPerAddressPerMinute" })
                builder.UseSetting(limit, "100000");
            builder.UseSetting("Demo:Seed", "true");
            builder.UseSetting("Demo:Password", Password);
            foreach (var (key, value) in extra ?? new Dictionary<string, string>())
                builder.UseSetting(key, value);
            if (services is not null)
                builder.ConfigureServices(services);
        });

    public async Task DisposeAsync()
    {
        using (var scope = App.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<FinlayDbContext>().Database.EnsureDeletedAsync();
        await App.DisposeAsync();
        if (_container is not null)
            await _container.DisposeAsync();
    }

    public HttpClient Anonymous() => App.CreateClient(new() { AllowAutoRedirect = false });

    /// <summary>Client signed in as one of the demo accounts, e.g. "medico1.playa".</summary>
    public async Task<HttpClient> As(string userName)
    {
        var client = Anonymous();
        if (!_tokens.TryGetValue(userName, out var token))
        {
            var response = await client.PostAsJsonAsync("/api/Authentication/login",
                new { email = $"{userName}@ejemplo.test", password = Password, token = "prueba" });
            response.EnsureSuccessStatusCode();
            token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
            _tokens[userName] = token;
        }
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public HttpClient With(string token)
    {
        var client = Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Who the account is and a session of it that is open.</summary>
    public async Task<(Guid UserId, Guid Session)> SessionOf(string userName)
    {
        await As(userName);
        return await Db(async db =>
        {
            var token = await db.RefreshTokens.Where(t => t.User.UserName == userName && !t.Revoked).Select(t => new { t.UserId, t.FamilyId }).FirstAsync();
            return (token.UserId, token.FamilyId);
        });
    }

    public async Task<T> Db<T>(Func<FinlayDbContext, Task<T>> query)
    {
        using var scope = App.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<FinlayDbContext>());
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture> { }
