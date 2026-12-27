using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Finlay.PharmaVigilance.Api.Common;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Infrastructure.Encryption;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting.Internal;
using Serilog.Core;
using Serilog.Events;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>What is written in the database, in the log and in the trail; limits, errors and start-up.</summary>
[Collection("api")]
public class ProtectionTests(ApiFixture api)
{
    // ---- Trail ----

    [Fact]
    public async Task The_trail_says_who_saw_changed_and_closed_each_report()
    {
        var report = await Reports.SendMinimal(api);
        await Reports.Assign(api, report.Id);
        await (await api.As("jefe.playa")).GetAsync($"/api/Report/municipal/{report.Id}");
        var reviewer = await api.As("medico1.playa");
        await reviewer.GetAsync($"/api/Report/reviewer/{report.Id}");
        await reviewer.GetAsync($"/api/Report/reviewer/{report.Id}"); // the same visit
        await Reports.PostReview(reviewer, Reports.Review(report, null, new { target = "subject", field = "allergies", value = "Alergia inventada" }));
        var admin = await api.As("admin.ficticio");
        await admin.GetAsync($"/api/Report/admin/detail?reportId={report.Id}");
        await (await api.As("medico2.playa")).GetAsync($"/api/Report/reviewer/{report.Id}"); // refused: they saw nothing

        var body = await admin.GetStringAsync($"/api/Report/{report.Id}/trail");
        var trail = JsonDocument.Parse(body).RootElement.EnumerateArray()
            .Select(t => $"{t.GetProperty("by").GetString() ?? "familia"} {t.GetProperty("action").GetString()} {t.GetProperty("what").GetString()}").ToList();

        Assert.Contains("familia Added AefiReport", trail);
        Assert.Contains("jefe.playa Added MedicalReviewAssignment", trail);
        Assert.Single(trail, "jefe.playa Viewed AefiReport");
        Assert.Single(trail, "medico1.playa Viewed AefiReport");
        Assert.Single(trail, "admin.ficticio Viewed AefiReport");
        Assert.Contains("medico1.playa Added MedicalReview", trail);
        Assert.Contains("medico1.playa Modified VaccinatedSubject", trail);
        Assert.DoesNotContain(trail, t => t.StartsWith("medico2"));
        Assert.DoesNotContain("inventada", body); // which field, never its value
    }

    [Fact]
    public async Task Nobody_can_change_the_trail()
    {
        await Reports.SendMinimal(api);
        await Assert.ThrowsAsync<InvalidOperationException>(() => api.Db(async db =>
        {
            db.AuditLogs.Remove(await db.AuditLogs.FirstAsync());
            return await db.SaveChangesAsync();
        }));
        // Nor going around the code: the database refuses too.
        await Assert.ThrowsAnyAsync<Exception>(() => api.Db(db => db.AuditLogs.ExecuteUpdateAsync(a => a.SetProperty(x => x.UserName, "otra"))));
        await Assert.ThrowsAnyAsync<Exception>(() => api.Db(db => db.AuditLogs.ExecuteDeleteAsync()));
    }

    // ---- At rest ----

    [Fact]
    public async Task Personal_data_is_encrypted_in_the_database_and_still_can_be_found()
    {
        var name = $"Ñandú Inventado {Guid.NewGuid():N}"[..24];
        const string identity = "19101012345", phone = "5377712345", text = "Relato inventado muy concreto";
        var dto = Reports.Minimal();
        dto["narrative"] = text;
        dto["vaccinatedSubject"] = new { fullName = name, identityNumber = identity, municipalityId = 10, address = text, medicalHistory = text, allergies = text };
        dto["reporter"] = new { fullName = name, phoneNumber = phone, email = "secreto@ejemplo.test", identityNumber = identity };
        var key = Guid.NewGuid().ToString();
        Assert.Equal(HttpStatusCode.Created, (await Reports.Post(api.Anonymous(), dto, key)).StatusCode);
        await Reports.AddDetails(api, key, new { target = "subject", field = "currentMedications", value = text });

        // Everything, column by column, as somebody with a copy of the database would read it.
        var everything = await api.Db(async db =>
        {
            var tables = await db.Database.SqlQueryRaw<string>("SELECT CONCAT(table_name, '.', column_name) AS `Value` FROM information_schema.columns WHERE table_schema = DATABASE() AND data_type IN ('varchar', 'text', 'longtext')").ToListAsync();
            var all = new List<string>();
            foreach (var parts in tables.Select(t => t.Split('.')))
#pragma warning disable EF1002
                all.AddRange((await db.Database.SqlQueryRaw<string>($"SELECT `{parts[1]}` AS `Value` FROM `{parts[0]}` WHERE `{parts[1]}` IS NOT NULL").ToListAsync()).Select(v => $"{parts[0]}.{parts[1]}: {v}"));
#pragma warning restore EF1002
            return all;
        });
        foreach (var secret in new[] { name, identity, phone, text, "secreto@ejemplo.test" })
            Assert.DoesNotContain(everything, v => v.Contains(secret));

        var head = await api.As("jefe.playa");
        foreach (var search in new[] { name[..10].ToLowerInvariant().Replace("ñ", "n"), phone, "77712" })
            Assert.Contains(name, await head.GetStringAsync($"/api/Report/municipal?state=all&pageNumber=1&pageSize=200&search={Uri.EscapeDataString(search)}"));
    }

    [Fact]
    public void A_changed_value_is_noticed()
    {
        var crypto = api.App.Services.GetRequiredService<EncryptionService>();
        var stored = crypto.Encrypt("dato ficticio");
        Assert.NotEqual(stored, crypto.Encrypt("dato ficticio"));
        Assert.Equal("dato ficticio", crypto.Decrypt(stored));
        Assert.Equal("de antes, sin cifrar", crypto.Decrypt("de antes, sin cifrar"));
        var bytes = Convert.FromBase64String(stored[3..]);
        bytes[^1] ^= 1;
        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() => crypto.Decrypt("c1:" + Convert.ToBase64String(bytes)));
        Assert.Equal("85010112345", crypto.DecryptOld(crypto.EncryptOld("85010112345")));
    }

    // ---- Log ----

    private sealed class Memory : ILogEventSink
    {
        private readonly SafeLogFormatter _format = new();
        public ConcurrentQueue<string> Lines { get; } = [];
        public void Emit(LogEvent logEvent)
        {
            var line = new StringWriter();
            _format.Format(logEvent, line);
            Lines.Enqueue(line.ToString());
        }
    }

    private sealed class BrokenEmail : IEmailService
    {
        public bool IsConfigured => true;
        public Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default) =>
            throw new HttpRequestException($"No se pudo escribir a {to}");
    }

    [Fact]
    public async Task The_log_has_no_names_phones_symptoms_or_tokens()
    {
        var log = new Memory();
        await using var app = api.CreateApp(services: s =>
        {
            s.AddSingleton<ILogEventSink>(log);
            s.AddSingleton<IEmailService>(new BrokenEmail());
        });
        var client = app.CreateClient();
        var dto = Reports.Minimal();
        dto["vaccinatedSubject"] = new { fullName = "Zutanito Registrado", municipalityId = 10 };
        dto["reporter"] = new { phoneNumber = "5388899900" };
        dto["adverseEvents"] = new[] { new { reportedAs = "Sarpullido registrado" } };
        Assert.Equal(HttpStatusCode.Created, (await Reports.Post(client, dto, Guid.NewGuid().ToString())).StatusCode);

        var login = await client.PostAsJsonAsync("/api/Authentication/login", new { email = "jefe.playa@ejemplo.test", password = ApiFixture.Password });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
        await client.PostAsJsonAsync("/api/Authentication/login", new { email = "jefe.playa@ejemplo.test", password = "Clave-Escrita-Mal-1" });
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        await client.GetAsync("/api/Report/municipal?pageNumber=1&pageSize=50&search=Zutanito%20Registrado");

        // An error of the database whose text carries the data: "Duplicate entry 'Zutanito...' for key".
        var logger = app.Services.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ProtectionTests>>();
        try { await api.Db(db => db.Database.ExecuteSqlRawAsync("INSERT INTO `Symptoms` (`Id`, `Name`, `NormalizedName`, `Category`, `IsActive`, `CreatedAt`, `UpdatedAt`) SELECT UUID(), `Name`, `NormalizedName`, `Category`, 1, NOW(), NOW() FROM `Symptoms` LIMIT 1")); }
        catch (Exception ex) { Assert.Contains("Duplicate entry", ex.Message); Microsoft.Extensions.Logging.LoggerExtensions.LogError(logger, ex, "Prueba"); }

        for (var i = 0; i < 40 && !log.Lines.Any(l => l.Contains("not sent")); i++)
            await Task.Delay(250);

        var all = string.Join("\n", log.Lines);
        Assert.Contains("stored", all);          // it does log what happens
        Assert.Contains("not sent", all);
        Assert.Contains("(MySQL 1062)", all);
        foreach (var secret in new[] { "Zutanito", "Registrado", "registrado", "5388899900", "Sarpullido", "@ejemplo.test", token[..20], "eyJ", ApiFixture.Password, "Clave-Escrita", "Duplicate" })
            Assert.DoesNotContain(secret, all);
    }

    // ---- Limits, sizes, headers and errors ----

    [Fact]
    public async Task Too_many_requests_get_a_wait_and_each_member_of_staff_has_their_own_limit()
    {
        var from = new RemoteAddress();
        await using var app = api.CreateApp(new Dictionary<string, string> { ["Limits:PerAddressPerMinute"] = "6", ["Limits:PerUserPerMinute"] = "4" },
            s => s.AddSingleton<IStartupFilter>(from));
        async Task<HttpResponseMessage> Panel(string account)
        {
            var client = app.CreateClient();
            client.DefaultRequestHeaders.Authorization = (await api.As(account)).DefaultRequestHeaders.Authorization;
            return await client.GetAsync("/api/MunicipalDashboard/overview");
        }

        for (var i = 0; i < 4; i++)
            Assert.Equal(HttpStatusCode.OK, (await Panel("jefe.playa")).StatusCode);
        var fifth = await Panel("jefe.playa");
        Assert.Equal(HttpStatusCode.TooManyRequests, fifth.StatusCode);
        Assert.InRange(fifth.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 91);
        // The same address, another person: they are not blocked by their colleague.
        Assert.Equal(HttpStatusCode.OK, (await Panel("jefe.matanzas")).StatusCode);

        async Task<HttpStatusCode> Family(string forwarded) => (await app.CreateClient().SendAsync(
            new(HttpMethod.Get, "/health") { Headers = { { "X-Forwarded-For", forwarded } } })).StatusCode;

        // Straight from the internet: writing another address in the header does not give a new limit.
        from.Value = "198.51.100.7";
        for (var i = 0; i < 6; i++)
            Assert.Equal(HttpStatusCode.OK, await Family($"203.0.113.{i}"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Family("203.0.113.99"));

        // Through our proxy, the address is the one that the proxy wrote: the last one.
        from.Value = "172.18.0.5";
        for (var i = 0; i < 6; i++)
            Assert.Equal(HttpStatusCode.OK, await Family($"10.9.9.{i}, 203.0.113.200"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Family("10.9.9.77, 203.0.113.200"));
        Assert.Equal(HttpStatusCode.OK, await Family("203.0.113.201"));
    }

    /// <summary>The test server has no real connections: this says where each one comes from.</summary>
    private sealed class RemoteAddress : IStartupFilter
    {
        public string Value { get; set; } = "198.51.100.1";
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, go) => { context.Connection.RemoteIpAddress = IPAddress.Parse(Value); return go(context); });
            next(app);
        };
    }

    [Fact]
    public async Task Answers_carry_the_headers_that_protect_them()
    {
        var response = await (await api.As("jefe.playa")).GetAsync("/api/Report/municipal?pageNumber=1&pageSize=5");
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.False(response.Headers.Contains("Server"));
    }

    [Theory]
    [InlineData("https://buena.ejemplo.test", true)]
    [InlineData("https://mala.ejemplo.test", false)]
    [InlineData("null", false)]
    public async Task Only_the_allowed_pages_can_call_from_a_browser(string origin, bool allowed)
    {
        await using var app = api.CreateApp(new Dictionary<string, string> { ["Cors:AllowedOrigins"] = "https://buena.ejemplo.test,*" });
        var response = await app.CreateClient().SendAsync(new(HttpMethod.Get, "/health") { Headers = { { "Origin", origin } } });
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData("""{"reporter":{"phoneNumber":"50000000"},"vaccinatedSubject":{"gender":"Marciano"}}""")]
    [InlineData("""{"reporter":{"phoneNumber":"50000000"},"vaccinatedSubject":{"gender":99}}""")]
    [InlineData("""{"reporter":{"phoneNumber":"50000000"},"vaccinatedSubject":null}""")]
    [InlineData("""{"reporter":{"phoneNumber":"<script>"}}""")]
    [InlineData("""{"reporter":{"phoneNumber":"50000000"},"vaccinations":[{"id":"11111111-1111-1111-1111-111111111111"},{"id":"11111111-1111-1111-1111-111111111111"}]}""")]
    [InlineData("""{"reporter":""")]
    [InlineData("[]")]
    [InlineData("")]
    public async Task Data_that_makes_no_sense_is_refused_without_inner_details(string body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/Report/createPublic") { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var response = await api.Anonymous().SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        foreach (var inner in new[] { "Finlay.", "System.", "JSON", "Json", "Exception", "LineNumber", "   at " })
            Assert.DoesNotContain(inner, text);
    }

    [Fact]
    public async Task An_error_of_the_database_is_not_shown()
    {
        var vaccine = await api.Db(db => db.Vaccines.Select(v => v.Id).FirstAsync());
        var response = await (await api.As("admin.ficticio")).DeleteAsync($"/api/Catalog?vaccineId={vaccine}");
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.DoesNotContain("foreign key", text);
        Assert.DoesNotContain("finlay_test", text);
    }

    // ---- Start-up ----

    [Fact]
    public void In_production_it_does_not_start_with_missing_weak_or_example_keys()
    {
        static string Key() => Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        var good = new Dictionary<string, string?>
        {
            ["JwtSettings:Secret"] = Key(), ["Encryption:AesKey"] = Key(), ["Encryption:BlindIndexKey"] = Key(),
            ["ConnectionStrings:AppDbConnectionString"] = $"server=mysql;database=x;uid=x;pwd={Key()};",
            ["Frontend:BaseUrl"] = "https://ejemplo.test"
        };
        static void Start(Dictionary<string, string?> values, string environment = "Production") => StartupChecks.Validate(
            new ConfigurationBuilder().AddInMemoryCollection(values).Build(), new HostingEnvironment { EnvironmentName = environment });

        Start(good);
        foreach (var (name, value) in new (string, string?)[]
        {
            ("JwtSettings:Secret", null), ("JwtSettings:Secret", "corta"), ("JwtSettings:Secret", new string('a', 64)), ("JwtSettings:Secret", ApiFixture.JwtSecret),
            ("JwtSettings:Secret", "clave-publica-solo-para-desarrollo-local-0123456789"),
            ("Encryption:AesKey", null), ("Encryption:AesKey", Convert.ToBase64String(new byte[32])), ("Encryption:AesKey", "MDAwMDAwMDAwMDAwMDAwMDAwMDAwMDAwMDAwMDAwMDA="),
            ("Encryption:BlindIndexKey", good["Encryption:AesKey"]),
            ("ConnectionStrings:AppDbConnectionString", null), ("ConnectionStrings:AppDbConnectionString", "server=mysql;uid=root;pwd=ficticia;"),
            ("ConnectionStrings:AppDbConnectionString", $"server=db.ejemplo.test;uid=x;pwd={Key()};SslMode=None"),
            ("Frontend:BaseUrl", "http://ejemplo.test"),
        })
        {
            var bad = new Dictionary<string, string?>(good) { [name] = value };
            var error = Assert.Throws<InvalidOperationException>(() => Start(bad));
            Assert.Contains(name.Replace(":", "__"), error.Message);
            if (value is { Length: > 10 })
                Assert.DoesNotContain(value, error.Message);
            Start(bad, "Development");
        }

        Assert.Throws<InvalidOperationException>(() => Start(new(good) { ["Demo:Seed"] = "true", ["Demo:Password"] = "Ficticia-2027!" }));
        Start(new(good) { ["Frontend:BaseUrl"] = "http://localhost:8088" });
    }
}
