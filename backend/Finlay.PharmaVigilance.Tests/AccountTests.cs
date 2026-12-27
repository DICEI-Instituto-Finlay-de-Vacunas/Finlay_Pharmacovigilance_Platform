using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>Passwords, waits after too many attempts, sessions and links.</summary>
[Collection("api")]
public class AccountTests(ApiFixture api)
{
    private const string New = "Otra-Frase-Larga-7";

    [Fact]
    public async Task Ten_wrong_passwords_make_the_account_wait_even_with_the_right_one()
    {
        var (email, _) = await NewReviewer();
        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await Login(email, "Equivocada-123")).StatusCode);

        var locked = await Login(email, New);
        Assert.Equal(HttpStatusCode.BadRequest, locked.StatusCode);
        // The answer does not tell a wait from a wrong password or from an account that does not exist.
        Assert.Equal(await Text(await Login("nadie@ejemplo.test", New)), await Text(locked));
        Assert.Equal(10, await api.Db(db => db.AuditLogs.CountAsync(a => a.Action == AuditActions.SignInFailed && a.UserName == email.Split('@', 2)[0])));

        await api.Db(db => db.Users.Where(u => u.Email == email).ExecuteUpdateAsync(u => u.SetProperty(x => x.LockoutEnd, DateTimeOffset.UtcNow.AddSeconds(-1))));
        Assert.Equal(HttpStatusCode.OK, (await Login(email, New)).StatusCode);
    }

    [Fact]
    public async Task Signing_out_closes_that_session_at_once_and_no_other()
    {
        var (email, _) = await NewReviewer();
        var phone = await Session.Open(api, email, New);
        var computer = await Session.Open(api, email, New);
        Assert.Equal(HttpStatusCode.OK, (await phone.Work()).StatusCode);

        var cookie = phone.Cookie;
        await phone.Post("logout");
        phone.Cookie = cookie; // even if somebody had copied it

        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.Work()).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.Refresh()).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await computer.Work()).StatusCode);
    }

    [Fact]
    public async Task Losing_the_answer_or_two_tabs_do_not_close_the_session()
    {
        var (email, _) = await NewReviewer();
        var session = await Session.Open(api, email, New);
        var old = session.Cookie;

        Assert.Equal(HttpStatusCode.OK, (await session.Refresh()).StatusCode);
        // The answer never arrived: the browser still has the old cookie.
        session.Cookie = old;
        Assert.Equal(HttpStatusCode.OK, (await session.Refresh()).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await session.Work()).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await session.Refresh()).StatusCode);
    }

    [Fact]
    public async Task An_old_key_used_again_closes_the_session_for_everybody()
    {
        var (email, userName) = await NewReviewer();
        var session = await Session.Open(api, email, New);
        var stolen = session.Cookie;
        await session.Refresh();
        await session.Refresh(); // the replacement was used: the first one can only be a copy

        var thief = new Session(api.Anonymous()) { Cookie = stolen };
        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.Refresh()).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.Work()).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.Refresh()).StatusCode);
        Assert.Equal(1, await api.Db(db => db.AuditLogs.CountAsync(a => a.Action == AuditActions.SessionStolen && a.UserName == userName)));
    }

    [Theory]
    [InlineData(-1, 0)]  // a week without using it
    [InlineData(6, -31)] // used every day, but opened a month ago
    public async Task A_session_ends_by_itself(int expiresInDays, int startedDaysAgo)
    {
        var (email, _) = await NewReviewer();
        var session = await Session.Open(api, email, New);
        await api.Db(db => db.RefreshTokens.Where(t => t.User.Email == email).ExecuteUpdateAsync(t => t
            .SetProperty(x => x.ExpiresAt, DateTime.UtcNow.AddDays(expiresInDays))
            .SetProperty(x => x.SessionStartedAt, DateTime.UtcNow.AddDays(startedDaysAgo))));
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.Refresh()).StatusCode);
    }

    [Fact]
    public async Task The_database_does_not_hold_anything_that_opens_a_session()
    {
        var (email, _) = await NewReviewer();
        var session = await Session.Open(api, email, New);
        var stored = await api.Db(db => db.RefreshTokens.Where(t => t.User.Email == email).Select(t => t.Token).ToListAsync());
        Assert.All(stored, t => Assert.DoesNotContain(t, HttpUtility.UrlDecode(session.Cookie)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await new Session(api.Anonymous()) { Cookie = stored[0] }.Refresh()).StatusCode);
    }

    [Fact]
    public async Task Whoever_forgot_the_password_sets_another_with_a_link_that_works_once()
    {
        var (email, userName) = await NewReviewer();
        var open = await Session.Open(api, email, New);

        Task<HttpResponseMessage> Forgot(string who) => api.Anonymous().PostAsJsonAsync("/api/Authentication/forgot-password", new { email = who });
        var (known, unknown) = (await Forgot(email), await Forgot("nadie@ejemplo.test"));
        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal((unknown.StatusCode, await unknown.Content.ReadAsStringAsync()), (known.StatusCode, await known.Content.ReadAsStringAsync()));
        Assert.Equal(1, await api.Db(async db =>
        {
            var id = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            return await db.OutboxMessages.CountAsync(m => m.Type == "RecoveryRequestedEvent" && m.Payload.Contains(id.ToString()));
        }));

        // Without email, the municipal head hands over the link; another municipality cannot.
        var reviewer = await api.Db(db => db.MedicalReviewers.Where(r => r.User.Email == email).Select(r => r.Id).SingleAsync());
        var url = $"/api/MedicalReviewer/{reviewer}/recovery-link";
        Assert.Equal(HttpStatusCode.NotFound, (await (await api.As("jefe.matanzas")).PostAsync(url, null)).StatusCode);
        var token = TokenOf(await (await (await api.As("jefe.playa")).PostAsync(url, null)).Content.ReadFromJsonAsync<JsonElement>());
        Assert.Equal("jefe.playa", await api.Db(db => db.AuditLogs.Where(a => a.Action == AuditActions.LinkCreated)
            .OrderByDescending(a => a.CreatedAt).Select(a => a.UserName).FirstAsync()));

        Assert.Contains("10 letras", await Text(await Reset(email, token, "Corta-1")));
        Assert.Contains("adivinar", await Text(await Reset(email, token, $"{userName}-A1")));
        Assert.Equal(HttpStatusCode.NoContent, (await Reset(email, token, "Mi Perro Corre 9 veces.")).StatusCode);
        Assert.Contains("ya se usó", await Text(await Reset(email, token, "Una Cuarta Frase 9 mas.")));

        Assert.Equal(HttpStatusCode.Unauthorized, (await open.Work()).StatusCode); // whoever was inside is out
        Assert.Equal(HttpStatusCode.BadRequest, (await Login(email, New)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(email, "Mi Perro Corre 9 veces.")).StatusCode);
    }

    [Fact]
    public async Task A_link_changed_by_hand_or_of_another_account_does_not_work()
    {
        var (email, _) = await NewReviewer();
        var (other, _) = await NewReviewer();
        var reviewer = await api.Db(db => db.MedicalReviewers.Where(r => r.User.Email == email).Select(r => r.Id).SingleAsync());
        var token = TokenOf(await (await (await api.As("jefe.playa")).PostAsync($"/api/MedicalReviewer/{reviewer}/recovery-link", null)).Content.ReadFromJsonAsync<JsonElement>());

        Assert.Equal(HttpStatusCode.BadRequest, (await Reset(other, token, "Mi Perro Corre 9 veces.")).StatusCode);
        // The first bytes are the date until which it is valid.
        Assert.Equal(HttpStatusCode.BadRequest, (await Reset(email, "AAAAB" + token[5..], "Mi Perro Corre 9 veces.")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Reset(email, "no es un enlace", "Mi Perro Corre 9 veces.")).StatusCode);
    }

    private Task<HttpResponseMessage> Login(string email, string password) =>
        api.Anonymous().PostAsJsonAsync("/api/Authentication/login", new { email, password });

    private Task<HttpResponseMessage> Reset(string email, string token, string password) =>
        api.Anonymous().PostAsJsonAsync("/api/Authentication/reset-password", new { email, token, password });

    private static async Task<string> Text(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString()!;

    private static string TokenOf(JsonElement body) =>
        HttpUtility.ParseQueryString(new Uri(body.GetProperty("link").GetString()!).Query)["token"]!;

    private static int _next = 100;

    /// <summary>An invented reviewer of Playa with an active account, so that no test disturbs another.</summary>
    private async Task<(string Email, string UserName)> NewReviewer()
    {
        var n = Interlocked.Increment(ref _next);
        var (name, head) = ($"medico.prueba{n}", await api.As("jefe.playa"));
        var register = await head.PostAsJsonAsync("/api/MedicalReviewer/register", new
        {
            userName = name, email = $"{name}@ejemplo.test", phoneNumber = "50000000", institution = "Policlínico ficticio",
            professionalLicense = $"PRU-{n}", identityNumber = $"900102{n:D5}"
        });
        Assert.True(register.IsSuccessStatusCode, await register.Content.ReadAsStringAsync());
        var id = await api.Db(db => db.MedicalReviewers.Where(r => r.User.UserName == name).Select(r => r.Id).SingleAsync());
        var token = TokenOf(await (await head.PostAsync($"/api/MedicalReviewer/{id}/activation-link", null)).Content.ReadFromJsonAsync<JsonElement>());
        var activate = await api.Anonymous().PostAsJsonAsync("/api/Authentication/complete-registration",
            new { email = $"{name}@ejemplo.test", token, password = New, professionalNumber = $"PRU-{n}" });
        Assert.True(activate.IsSuccessStatusCode, await activate.Content.ReadAsStringAsync());
        return ($"{name}@ejemplo.test", name);
    }

    /// <summary>A browser: it keeps the cookie and the access token.</summary>
    private sealed class Session(HttpClient client)
    {
        public string Cookie { get; set; } = "";
        private string _token = "";

        public static async Task<Session> Open(ApiFixture api, string email, string password)
        {
            var session = new Session(api.Anonymous());
            Assert.Equal(HttpStatusCode.OK, (await session.Post("login", new { email, password })).StatusCode);
            return session;
        }

        public Task<HttpResponseMessage> Refresh() => Post("refresh");

        public Task<HttpResponseMessage> Work() =>
            client.SendAsync(new(HttpMethod.Get, "/api/Report/reviewer?pageNumber=1&pageSize=5") { Headers = { { "Authorization", $"Bearer {_token}" } } });

        public async Task<HttpResponseMessage> Post(string action, object? body = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/Authentication/{action}") { Content = JsonContent.Create(body ?? new { }) };
            if (Cookie != "")
                request.Headers.Add("Cookie", $"refreshToken={HttpUtility.UrlEncode(HttpUtility.UrlDecode(Cookie))}");
            var response = await client.SendAsync(request);
            if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
            {
                var cookie = cookies.Single();
                Assert.Contains("httponly", cookie);
                Cookie = cookie.Split(';')[0]["refreshToken=".Length..];
            }
            if (response.IsSuccessStatusCode && action != "logout")
                _token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
            return response;
        }
    }
}
