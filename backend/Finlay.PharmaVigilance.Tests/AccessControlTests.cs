using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>
/// One row per action of the API: who may call it. Adding an action without adding it here fails
/// <see cref="Every_action_is_classified"/>, so nothing can be published without deciding its access.
/// </summary>
[Collection("api")]
public class AccessControlTests(ApiFixture api)
{
    private const string Public = "public";
    private const string Admin = "Admin";
    private const string Head = "SectionResponsible";
    private const string Reviewer = "MedicalReviewer";

    private static readonly Dictionary<string, string> Accounts = new()
    {
        [Admin] = "admin.ficticio",
        [Head] = "jefe.playa",
        [Reviewer] = "medico1.playa",
    };

    private static readonly Dictionary<string, string> Rules = new()
    {
        ["POST api/Authentication/login"] = Public,
        ["POST api/Authentication/register/admins"] = Public, // closed by configuration, see below
        ["POST api/Authentication/complete-registration"] = Public,
        ["POST api/Authentication/refresh"] = Public,
        ["POST api/Authentication/logout"] = Public,
        ["POST api/Report/createPublic"] = Public,
        ["GET api/Report/get-report"] = Public, // only the status, see ReportTests
        ["POST api/Report/complement"] = Public, // only with the key of the phone that sent it
        ["GET api/GetCatalog/vaccines/actives"] = Public,
        ["GET api/GetCatalog/symptoms/actives"] = Public,
        ["GET api/VaccinationCenter/getByMunicipality"] = Public,
        ["GET api/Lot/getByVaccine"] = Public,

        ["GET api/User"] = Admin,
        ["GET api/User/{userId:Guid}"] = Admin,
        ["GET api/User/search/{userName}"] = Admin,
        ["DELETE api/User/{userId:Guid}"] = Admin,
        ["POST api/SectionResponsible/register"] = Admin,
        ["GET api/SectionResponsible/GetAll"] = Admin,
        ["GET api/SectionResponsible/searchbymunicipality"] = Admin,
        ["POST api/VaccinationCenter/register"] = Admin,
        ["POST api/Lot/register"] = Admin,
        ["GET api/Manufacturer"] = Admin,
        ["POST api/Catalog/register/symptom"] = Admin,
        ["POST api/Catalog/register/vaccine"] = Admin,
        ["POST api/Catalog/updateStatus/symptom"] = Admin,
        ["POST api/Catalog/updateStatus/vaccine"] = Admin,
        ["DELETE api/Catalog"] = Admin,
        ["GET api/GetCatalog/vaccine"] = Admin,
        ["GET api/GetCatalog/symptom"] = Admin,
        ["GET api/GetCatalog/finlayVaccines"] = Admin,
        ["GET api/AdminDashboard/report"] = Admin,
        ["GET api/AdminDashboard/performance"] = Admin,
        ["GET api/AdminDashboard/vaccines"] = Admin,
        ["GET api/Report/unassigned"] = Admin,
        ["POST api/Report/{reportId:guid}/route"] = Admin,
        ["GET api/Report/admin/summary"] = Admin,
        ["GET api/Report/admin/detail"] = Admin,
        ["DELETE api/MedicalReview"] = Admin,

        ["POST api/MedicalReviewer/register"] = Head,
        ["GET api/MedicalReviewer/by-current-user-municipality"] = Head,
        ["GET api/MedicalReviewer/summary"] = Head,
        ["GET api/VaccinationCenter/getBySectionResponsible"] = Head,
        ["POST api/MedicalReviewer/{medicalReviewerId:guid}/activation-link"] = Head,
        ["GET api/Report/municipal"] = Head,
        ["GET api/Report/municipal/{reportId:guid}"] = Head,
        ["POST api/MedicalReviewAssignment/create"] = Head,
        ["POST api/MedicalReviewAssignment/reassigned"] = Head,
        ["DELETE api/MedicalReviewAssignment/delete"] = Head,
        ["POST api/ReportDuplicate/{id}/resolve"] = Head,
        ["GET api/ReportDuplicate/pending"] = Head,
        ["GET api/ReportDuplicate/{id}"] = Head,
        ["GET api/MunicipalDashboard/overview"] = Head,
        ["GET api/MunicipalDashboard/doctors-performance"] = Head,
        ["GET api/MunicipalDashboard/stats_municipal"] = Head,

        ["GET api/Report/reviewer"] = Reviewer,
        ["GET api/Report/reviewer/{reportId:guid}"] = Reviewer,
        ["POST api/Report/staff"] = Reviewer,
        ["POST api/MedicalReview"] = Reviewer,
    };

    public static TheoryData<string, string> Protected()
    {
        var data = new TheoryData<string, string>();
        foreach (var (action, rule) in Rules.Where(r => r.Value != Public))
            data.Add(action, rule);
        return data;
    }

    [Fact]
    public void Every_action_is_classified()
    {
        var actions = api.App.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() != null)
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods
                .Select(m => $"{m} {e.RoutePattern.RawText}"))
            .ToHashSet();

        Assert.Empty(actions.Except(Rules.Keys));
        Assert.Empty(Rules.Keys.Except(actions));
    }

    [Theory, MemberData(nameof(Protected))]
    public async Task Without_session_is_401(string action, string rule)
    {
        Assert.NotEqual(Public, rule);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(api.Anonymous(), action)).StatusCode);
    }

    [Theory, MemberData(nameof(Protected))]
    public async Task With_any_other_role_is_403(string action, string rule)
    {
        foreach (var other in Accounts.Where(a => !rule.Split(',').Contains(a.Key)))
            Assert.Equal(HttpStatusCode.Forbidden, (await Call(await api.As(other.Value), action)).StatusCode);
    }

    [Theory, MemberData(nameof(Protected))]
    public async Task With_the_right_role_gets_through(string action, string rule)
    {
        foreach (var role in rule.Split(','))
        {
            var response = await Call(await api.As(Accounts[role]), action);
            Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.True((int)response.StatusCode < 500, $"{action} answered {(int)response.StatusCode}");
        }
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
        var path = "/" + parts[1]
            .Replace("{userId:Guid}", none).Replace("{id}", none).Replace("{reportId:guid}", none).Replace("{medicalReviewerId:guid}", none).Replace("{userName}", "nadie")
            + $"?pageNumber=1&pageSize=5&reportId={none}&id={none}&assignmentId={none}&vaccineId={none}"
            + $"&symptomId={none}&municipalityId=10&isActive=true";
        var request = new HttpRequestMessage(new HttpMethod(parts[0]), path);
        request.Headers.Add("Idempotency-Key", none);
        if (parts[0] == "POST")
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        return client.SendAsync(request);
    }
}
