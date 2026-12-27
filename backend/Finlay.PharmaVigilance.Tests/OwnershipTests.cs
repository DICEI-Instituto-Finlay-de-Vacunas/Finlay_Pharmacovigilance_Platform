using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>The right role is not enough: each person only reaches what is theirs.</summary>
[Collection("api")]
public class OwnershipTests(ApiFixture api)
{
    [Fact]
    public async Task A_report_goes_from_sent_to_assigned_to_reviewed()
    {
        var report = await Reports.Send(api);
        Assert.Equal(HttpStatusCode.Created, (await Reports.Assign(api, report.Id)).StatusCode);

        var reviewer = await api.As("medico1.playa");
        Assert.Contains(report.Id.ToString(), await List(reviewer));

        var response = await reviewer.PostAsJsonAsync("/api/MedicalReview", Reports.Review(report));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        Assert.Equal("Approved", await api.Db(db => db.AefiReport.Where(r => r.Id == report.Id).Select(r => r.Status.ToString()).SingleAsync()));
    }

    [Fact]
    public async Task A_reviewer_neither_sees_nor_reviews_the_report_of_another()
    {
        var report = await Reports.Send(api);
        await Reports.Assign(api, report.Id);

        foreach (var other in new[] { "medico2.playa", "medico1.matanzas" })
        {
            var client = await api.As(other);
            Assert.DoesNotContain(report.Id.ToString(), await List(client));
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/Report/reviewer/{report.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/MedicalReview", Reports.Review(report))).StatusCode);
        }
    }

    [Fact]
    public async Task A_municipal_head_only_reaches_their_municipality()
    {
        var report = await Reports.Send(api);
        const string url = "/api/Report/municipal?pageNumber=1&pageSize=200";

        Assert.Contains(report.Id.ToString(), await (await api.As("jefe.playa")).GetStringAsync(url));
        Assert.DoesNotContain(report.Id.ToString(), await (await api.As("jefe.matanzas")).GetStringAsync(url));

        Assert.Equal(HttpStatusCode.NotFound, (await (await api.As("jefe.matanzas")).GetAsync($"/api/Report/municipal/{report.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Reports.Assign(api, report.Id, "jefe.matanzas", "medico1.matanzas")).StatusCode);

        await Reports.Assign(api, report.Id);
        var assignment = await api.Db(db => db.MedicalReviewAssignments.Where(a => a.AefiReportId == report.Id).Select(a => a.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.Forbidden,
            (await (await api.As("jefe.matanzas")).DeleteAsync($"/api/MedicalReviewAssignment/delete?assignmentId={assignment}")).StatusCode);
    }

    [Fact]
    public async Task A_possible_duplicate_is_only_seen_and_resolved_in_its_municipality()
    {
        var original = await Reports.Send(api, identityNumber: "20010177777");
        await Reports.Send(api, identityNumber: "20010177777");
        var duplicate = await api.Db(db => db.ReportDuplicates.Where(d => d.AefiReportOriginalId == original.Id).Select(d => d.Id).SingleAsync());

        Assert.Equal(HttpStatusCode.OK, (await (await api.As("jefe.playa")).GetAsync($"/api/ReportDuplicate/{duplicate}")).StatusCode);

        var outsider = await api.As("jefe.matanzas");
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"/api/ReportDuplicate/{duplicate}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await outsider.PostAsJsonAsync($"/api/ReportDuplicate/{duplicate}/resolve", new { verdict = "SeparateAsNew" })).StatusCode);
    }

    [Fact]
    public async Task A_new_reviewer_can_only_sign_in_after_activating_the_account()
    {
        var head = await api.As("jefe.playa");
        var register = await head.PostAsJsonAsync("/api/MedicalReviewer/register", new
        {
            userName = "medico.nuevo", email = "medico.nuevo@ejemplo.test", phoneNumber = "50000000",
            institution = "Policlínico ficticio", professionalLicense = "FICT-900", identityNumber = "90010190001",
            password = "Password-que-se-ignora-1!"
        });
        Assert.True(register.IsSuccessStatusCode, await register.Content.ReadAsStringAsync());

        Task<HttpResponseMessage> Login(string password) => api.Anonymous().PostAsJsonAsync("/api/Authentication/login",
            new { email = "medico.nuevo@ejemplo.test", password });
        Assert.Equal(HttpStatusCode.BadRequest, (await Login("Password-que-se-ignora-1!")).StatusCode);

        // The municipal head hands over the link when the email does not arrive.
        var id = await api.Db(db => db.MedicalReviewers.Where(r => r.User.UserName == "medico.nuevo").Select(r => r.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.NotFound,
            (await (await api.As("jefe.matanzas")).PostAsync($"/api/MedicalReviewer/{id}/activation-link", null)).StatusCode);
        var link = (await (await head.PostAsync($"/api/MedicalReviewer/{id}/activation-link", null)).Content
            .ReadFromJsonAsync<Dictionary<string, string>>())!["link"];
        var token = System.Web.HttpUtility.ParseQueryString(new Uri(link).Query)["token"];

        var activate = await api.Anonymous().PostAsJsonAsync("/api/Authentication/complete-registration",
            new { email = "medico.nuevo@ejemplo.test", token, password = "Elegida-Por-Ella-1!", professionalNumber = "FICT-900" });
        Assert.True(activate.IsSuccessStatusCode, await activate.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, (await Login("Elegida-Por-Ella-1!")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await head.PostAsync($"/api/MedicalReviewer/{id}/activation-link", null)).StatusCode);
    }

    private static Task<string> List(HttpClient client) =>
        client.GetStringAsync("/api/Report/reviewer?pageNumber=1&pageSize=200");
}
