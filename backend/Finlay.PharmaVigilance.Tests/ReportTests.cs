using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Finlay.PharmaVigilance.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Tests;

[Collection("api")]
public class ReportTests(ApiFixture api)
{
    [Fact]
    public async Task A_minimal_report_stores_no_invented_data()
    {
        var report = await Reports.SendMinimal(api);

        var vaccination = Assert.Single(report.Vaccinations);
        Assert.Null(vaccination.VaccineId);
        Assert.Null(vaccination.LotId);
        Assert.Null(vaccination.VaccinationCenterId);
        Assert.Null(vaccination.AdministrationDate);
        Assert.Equal(DatePrecision.NotReported, vaccination.DatePrecision);
        Assert.Equal(AdministrationSite.NotReported, vaccination.Site);
        Assert.Equal(DoseNumber.NotReported, vaccination.DoseNumber);
        Assert.Equal("No sabe cuál", vaccination.ReportedVaccine);

        var fever = Assert.Single(report.AdverseEvents);
        Assert.Equal("Fiebre", fever.ReportedAs);
        Assert.NotNull(fever.SymptomId); // same words as in the catalog
        Assert.Null(fever.StartDate);
        Assert.Equal(SeverityLevel.NotReported, fever.SeverityLevel);
        Assert.Equal(Intensity.NotReported, fever.Intensity);
        Assert.Equal(PatientStatus.Unknown, fever.CurrentStatus);
        Assert.All(new[] { fever.VisitedDoctor, fever.WentToEmergencyRoom, fever.WasHospitalized, fever.PermanentDisability,
            fever.Anomaly, fever.NoComplications, fever.ResultedInDeath }, Assert.Null);

        Assert.Null(report.VaccinatedSubject.IdentityNumber);
        Assert.Null(report.VaccinatedSubject.IsPregnant);
        Assert.Null(report.VaccinatedSubject.Address);
        Assert.Null(report.Reporter.Email);
        Assert.Null(report.Reporter.FullName);
        Assert.Null(report.Reporter.IdentityNumberEncrypted);
        Assert.Equal(ReporterRelationship.NotReported, report.Reporter.ReporterRelationship);
        Assert.Null(report.Narrative);
    }

    [Fact]
    public async Task Without_any_way_to_contact_it_explains_what_is_missing()
    {
        var dto = Reports.Minimal();
        dto["reporter"] = new { };
        var response = await Reports.Post(api.Anonymous(), dto, Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("teléfono o un correo", JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Sending_the_same_report_many_times_at_once_stores_only_one()
    {
        var key = Guid.NewGuid().ToString();
        var dto = Reports.Minimal();
        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Reports.Post(api.Anonymous(), dto, key)));

        var codes = await Task.WhenAll(responses.Select(async r =>
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            return JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("data").GetProperty("notificationNumber").GetString();
        }));
        Assert.Single(codes.Distinct());
        Assert.Equal(1, await api.Db(db => db.AefiReport.CountAsync(r => r.IdempotencyKey == key)));
    }

    [Theory]
    [InlineData(1)]    // a municipality without a municipal head
    [InlineData(null)] // a family that did not say where they live
    public async Task Without_a_municipal_head_it_waits_in_the_administrator_tray(int? municipalityId)
    {
        var report = await Reports.SendMinimal(api, municipalityId);
        Assert.Empty(report.Alerts);

        var admin = await api.As("admin.ficticio");
        const string tray = "/api/Report/unassigned?pageNumber=1&pageSize=200";
        Assert.Contains(report.Id.ToString(), await admin.GetStringAsync(tray));

        var head = await api.Db(db => db.SectionResponsibles.Where(s => s.User.UserName == "jefe.playa").Select(s => s.Id).SingleAsync());
        var route = await admin.PostAsJsonAsync($"/api/Report/{report.Id}/route", new { sectionResponsibleId = head });
        Assert.Equal(HttpStatusCode.NoContent, route.StatusCode);

        Assert.DoesNotContain(report.Id.ToString(), await admin.GetStringAsync(tray));
        Assert.Contains(report.Id.ToString(), await (await api.As("jefe.playa")).GetStringAsync("/api/Report/municipal?pageNumber=1&pageSize=200"));
        Assert.Equal(HttpStatusCode.Created, (await Reports.Assign(api, report.Id)).StatusCode);
    }

    [Fact]
    public async Task The_public_status_never_returns_personal_data()
    {
        var report = await Reports.SendMinimal(api);
        var typed = report.NotificationNumber.Replace("-", " ").ToLowerInvariant();
        var body = await api.Anonymous().GetStringAsync($"/api/Report/get-report?notificationNumber={Uri.EscapeDataString(typed)}");

        Assert.Equal(new[] { "notificationNumber", "status", "receivedAt", "assignedAt", "reviewedAt" },
            JsonDocument.Parse(body).RootElement.EnumerateObject().Select(p => p.Name));
        Assert.Equal(HttpStatusCode.NotFound, (await api.Anonymous().GetAsync("/api/Report/get-report?notificationNumber=AAA-AAA")).StatusCode);
    }

    [Fact]
    public async Task The_family_adds_details_later_without_replacing_what_it_said()
    {
        var key = Guid.NewGuid().ToString();
        await Reports.Post(api.Anonymous(), Reports.Minimal(), key);
        var report = await Reports.Load(api, key);
        object lot = new { target = $"vaccination:{report.Vaccinations.Single().Id}", field = "lot", value = "FICT-7" };

        Assert.Equal(HttpStatusCode.NoContent, (await Reports.AddDetails(api, key, lot, new { target = "subject", field = "allergies", value = "Ninguna" })).StatusCode);
        // A retry after losing the answer changes nothing.
        Assert.Equal(HttpStatusCode.NoContent, (await Reports.AddDetails(api, key, lot)).StatusCode);

        var updated = await Reports.Load(api, key);
        Assert.Equal("FICT-7", updated.Vaccinations.Single().ReportedLot);
        Assert.Equal(report.Version + 1, updated.Version);
        Assert.Equal(2, updated.Contributions.Count);
        Assert.All(updated.Contributions, c => Assert.Equal("Family", c.Origin));

        Assert.Equal(HttpStatusCode.NotFound, (await Reports.AddDetails(api, Guid.NewGuid().ToString(), lot)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Reports.AddDetails(api, key, new { target = "subject", field = "fullName", value = "Otra" })).StatusCode);
    }

    [Fact]
    public async Task A_paper_report_goes_to_the_municipal_head_of_the_reviewer()
    {
        var dto = Reports.Minimal(municipalityId: null);
        dto["source"] = "Paper";
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/Report/staff") { Content = JsonContent.Create(dto) };
        var key = Guid.NewGuid().ToString();
        request.Headers.Add("Idempotency-Key", key);
        var response = await (await api.As("medico1.matanzas")).SendAsync(request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        var report = await Reports.Load(api, key);
        Assert.Equal(ReportSource.Paper, report.Source);
        Assert.Contains(report.Id.ToString(), await (await api.As("jefe.matanzas")).GetStringAsync("/api/Report/municipal?pageNumber=1&pageSize=200"));
    }

    [Fact]
    public async Task Two_reports_of_the_same_child_from_the_same_phone_are_only_suspected()
    {
        var dto = Reports.Minimal();
        var (first, second) = (Guid.NewGuid().ToString(), Guid.NewGuid().ToString());
        await Reports.Post(api.Anonymous(), dto, first);
        dto["vaccinations"] = Array.Empty<object>();
        dto["adverseEvents"] = Array.Empty<object>();
        await Reports.Post(api.Anonymous(), dto, second);

        Assert.Equal(ReportStatus.Submitted, (await Reports.Load(api, first)).Status);
        Assert.Equal(ReportStatus.Draft, (await Reports.Load(api, second)).Status);
        Assert.Contains((await Reports.Load(api, second)).Id.ToString(),
            await (await api.As("jefe.playa")).GetStringAsync("/api/ReportDuplicate/pending?pageNumber=1&pageSize=200"));
    }

    [Fact]
    public async Task The_municipal_chart_counts_real_reports()
    {
        await Reports.SendMinimal(api, 11);
        var real = await api.Db(db => db.AefiReport.CountAsync(r => r.VaccinatedSubject.MunicipalityId == 11
            || r.Alerts.Any(a => a.SectionResponsible.MunicipalityId == 11)));
        foreach (var period in new[] { "7d", "1m", "6m" })
        {
            var body = await (await api.As("jefe.matanzas")).GetFromJsonAsync<JsonElement>($"/api/MunicipalDashboard/stats_municipal?period={period}");
            Assert.Equal(real, body.GetProperty("reportsTimeline").EnumerateArray().Sum(p => p.GetProperty("totalReports").GetInt32()));
        }
    }
}
