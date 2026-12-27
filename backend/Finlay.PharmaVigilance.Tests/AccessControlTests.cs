using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>
/// The rules are the table of docs/seguridad/accesos.md. Adding an action to the API without
/// writing there who may use it fails <see cref="The_server_has_exactly_the_actions_of_the_table"/>.
/// What each person may reach with the right role is in OwnershipTests.
/// </summary>
[Collection("api")]
public class AccessControlTests(ApiFixture api)
{
    private const string Anybody = "cualquiera";

    /// <summary>Name in the table, role in the server and an account with it.</summary>
    private static readonly Dictionary<string, (string Role, string Account)> Roles = new()
    {
        ["Admin"] = ("Admin", "admin.ficticio"),
        ["Jefe"] = ("SectionResponsible", "jefe.playa"),
        ["Médico"] = ("MedicalReviewer", "medico1.playa"),
    };

    private static readonly Dictionary<string, string> Rules =
        Regex.Matches(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "accesos.md")), @"^\| `([A-Z]+ [^`]+)` \| ([^|]+) \|", RegexOptions.Multiline)
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.Trim());

    public static TheoryData<string> Protected() => new(Rules.Where(r => r.Value != Anybody).Select(r => r.Key));

    private Dictionary<string, Endpoint> Actions() => api.App.Services.GetRequiredService<EndpointDataSource>().Endpoints
        .OfType<RouteEndpoint>()
        .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
            .Select(m => (Name: $"{m} {e.RoutePattern.RawText}", Endpoint: (Endpoint)e)))
        .ToDictionary(x => x.Name, x => x.Endpoint);

    [Fact]
    public void The_server_has_exactly_the_actions_of_the_table()
    {
        Assert.All(Rules.Values, who => Assert.True(who == Anybody || Roles.ContainsKey(who), $"Rol desconocido en la tabla: {who}"));
        Assert.Empty(Actions().Keys.Except(Rules.Keys));
        Assert.Empty(Rules.Keys.Except(Actions().Keys));
    }

    [Fact]
    public void Each_action_declares_the_role_of_the_table_and_no_other()
    {
        foreach (var (name, endpoint) in Actions())
        {
            var open = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            Assert.True(open == (Rules[name] == Anybody), $"{name}: abierta en el servidor = {open}");
            if (!open)
                Assert.Equal([Roles[Rules[name]].Role], endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Roles).Distinct());
        }
    }

    [Theory, MemberData(nameof(Protected))]
    public async Task Only_the_role_of_the_table_gets_through(string action)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(api.Anonymous(), action)).StatusCode);

        foreach (var (role, (_, account)) in Roles)
        {
            var response = await Call(await api.As(account), action);
            if (role != Rules[action])
            {
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
                continue;
            }
            Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.True((int)response.StatusCode < 500, $"{action} contestó {(int)response.StatusCode}");
        }
    }

    [Theory, MemberData(nameof(Protected))]
    public async Task A_session_that_is_over_or_forged_does_not_get_through(string action)
    {
        var (role, account) = Roles[Rules[action]];
        var (userId, session) = await api.SessionOf(account);

        // The same data is accepted when everything is right: what stops the others is what is wrong in them.
        var valid = Tokens.Create(userId, account, role, session);
        Assert.NotEqual(HttpStatusCode.Unauthorized, (await Call(api.With(valid), action)).StatusCode);

        foreach (var (what, token) in new Dictionary<string, string>
        {
            ["caducado"] = Tokens.Create(userId, account, role, session, minutes: -5),
            ["firmado con otra clave"] = Tokens.Create(userId, account, role, session, secret: "otra-clave-ficticia-0123456789-abcdefghij"),
            ["sin firma"] = Tokens.Unsigned(valid),
            ["de una sesión que no existe"] = Tokens.Create(userId, account, role, Guid.NewGuid()),
            ["de otra plataforma"] = Tokens.Create(userId, account, role, session, issuer: "otra"),
        })
            Assert.True(HttpStatusCode.Unauthorized == (await Call(api.With(token), action)).StatusCode, $"{action} aceptó un pase {what}");
    }

    [Fact]
    public async Task An_unknown_api_path_does_not_answer_without_session()
    {
        var response = await api.Anonymous().GetAsync("/api/no-existe");
        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrators_cannot_be_registered_in_production()
    {
        await using var app = api.CreateApp(new Dictionary<string, string> { ["Setup:AllowAdminRegistration"] = "false" });
        var response = await app.CreateClient().PostAsync("/api/Authentication/register/admins", new StringContent(
            """{"userName":"otro.admin","email":"otro@ejemplo.test","password":"Solo-Pruebas-2027!","phoneNumber":"50000000"}""",
            Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static Task<HttpResponseMessage> Call(HttpClient client, string action)
    {
        var parts = action.Split(' ');
        var none = Guid.NewGuid().ToString();
        var path = "/" + Regex.Replace(parts[1], @"\{\w+(:\w+)?\}", none)
            + $"?pageNumber=1&pageSize=5&reportId={none}&id={none}&assignmentId={none}&vaccineId={none}"
            + $"&symptomId={none}&municipalityId=10&isActive=true";
        var request = new HttpRequestMessage(new HttpMethod(parts[0]), path);
        request.Headers.Add("Idempotency-Key", none);
        if (parts[0] == "POST")
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        return client.SendAsync(request);
    }
}
