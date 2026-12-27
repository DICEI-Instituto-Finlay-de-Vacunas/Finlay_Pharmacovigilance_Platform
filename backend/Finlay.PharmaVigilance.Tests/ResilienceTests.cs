using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Finlay.PharmaVigilance.Tests;

[Collection("api")]
public class ResilienceTests(ApiFixture api)
{
    private sealed class FakeEmail(bool works) : IEmailService
    {
        public ConcurrentBag<string> Sent { get; } = [];
        public bool IsConfigured => true;
        public Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default)
        {
            if (!works) throw new HttpRequestException("sin conexión");
            Sent.Add(subject);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Pending_notices_survive_a_restart()
    {
        // The mail server is down while the report arrives, and then this server is switched off.
        var report = await Reports.SendMinimal(api);
        await Reports.Assign(api, report.Id);
        await using (var broken = api.CreateApp(services: s => s.AddSingleton<IEmailService>(new FakeEmail(false))))
        {
            _ = broken.Services;
            await Until(() => api.Db(db => db.OutboxMessages.AnyAsync(m => m.Payload.Contains(report.NotificationNumber) && m.Attempts > 0)));
        }
        Assert.Equal(2, await api.Db(db => db.OutboxMessages.CountAsync(m => m.Payload.Contains(report.NotificationNumber) && m.ProcessedAtUtc == null)));

        await api.Db(db => db.OutboxMessages.Where(m => m.ProcessedAtUtc == null)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.NextAttemptAtUtc, DateTime.UtcNow.AddSeconds(-1))));
        var email = new FakeEmail(true);
        await using var restarted = api.CreateApp(services: s => s.AddSingleton<IEmailService>(email));
        _ = restarted.Services;
        await Until(() => api.Db(async db => !await db.OutboxMessages.AnyAsync(m => m.ProcessedAtUtc == null)));

        Assert.Equal(2, email.Sent.Count(s => s.Contains(report.NotificationNumber)));
    }

    private sealed class FakeCaptcha(CaptchaResult result) : ICaptchaService
    {
        public Task<CaptchaResult> VerifyAsync(string? token) => Task.FromResult(result);
    }

    [Fact]
    public async Task Without_the_captcha_service_reports_get_in_with_stricter_limits()
    {
        await using var app = api.CreateApp(new Dictionary<string, string> { ["Abuse:ReportsPerHour"] = "2" },
            s => s.AddSingleton<ICaptchaService>(new FakeCaptcha(CaptchaResult.Unavailable)));
        var client = app.CreateClient();
        var key = Guid.NewGuid().ToString();
        var dto = Reports.Minimal();
        Assert.Equal(HttpStatusCode.Created, (await Reports.Post(client, dto, key)).StatusCode);
        Assert.False((await Reports.Load(api, key)).SenderVerified);
        Assert.Equal(HttpStatusCode.Created, (await Reports.Post(client, Reports.Minimal(), Guid.NewGuid().ToString())).StatusCode);

        var third = await Reports.Post(client, Reports.Minimal(), Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.NotNull(third.Headers.RetryAfter);

        // A retry of something already stored is always answered.
        Assert.Equal(HttpStatusCode.Created, (await Reports.Post(client, dto, key)).StatusCode);
    }

    [Fact]
    public async Task A_rejected_captcha_and_a_filled_trap_do_not_get_in()
    {
        await using var app = api.CreateApp(services: s => s.AddSingleton<ICaptchaService>(new FakeCaptcha(CaptchaResult.Rejected)));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Reports.Post(app.CreateClient(), Reports.Minimal(), Guid.NewGuid().ToString())).StatusCode);

        var trapped = Reports.Minimal();
        trapped["website"] = "http://ejemplo.test";
        Assert.Equal(HttpStatusCode.BadRequest, (await Reports.Post(api.Anonymous(), trapped, Guid.NewGuid().ToString())).StatusCode);
    }

    [Fact]
    public async Task Staff_can_sign_in_without_the_captcha_service_but_not_guess_passwords()
    {
        await using var app = api.CreateApp(new Dictionary<string, string> { ["Abuse:LoginsPerQuarter"] = "3" },
            s => s.AddSingleton<ICaptchaService>(new FakeCaptcha(CaptchaResult.Unavailable)));
        var client = app.CreateClient();
        Task<HttpResponseMessage> Login(string password) =>
            client.PostAsJsonAsync("/api/Authentication/login", new { email = "jefe.playa@ejemplo.test", password });

        Assert.Equal(HttpStatusCode.OK, (await Login(ApiFixture.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Login("contraseña-mala")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Login("contraseña-mala")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login("contraseña-mala")).StatusCode);
    }

    [Theory]
    // Past dates, so that the result does not depend on how recent the time zone data is.
    [InlineData("2025-01-15T12:00:00Z", "2025-01-15T07:00:00")] // standard time
    [InlineData("2025-07-15T12:00:00Z", "2025-07-15T08:00:00")] // daylight saving time
    public void Cuban_time_follows_the_time_zone_data(string utc, string cuba) =>
        Assert.Equal(DateTime.Parse(cuba), CubaTime.Normalize(DateTime.Parse(utc).ToUniversalTime()));

    private static async Task Until(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 60; i++)
        {
            if (await condition()) return;
            await Task.Delay(250);
        }
        Assert.Fail("It did not happen in 15 seconds.");
    }
}
