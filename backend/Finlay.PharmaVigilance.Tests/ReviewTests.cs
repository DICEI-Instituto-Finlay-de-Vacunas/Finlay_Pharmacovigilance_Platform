using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Tests;

[Collection("api")]
public class ReviewTests(ApiFixture api)
{
    [Fact]
    public async Task The_reviewer_reaches_every_report_with_the_urgent_and_oldest_first()
    {
        var sent = new List<Guid>();
        for (var i = 0; i < 12; i++)
            sent.Add((await Reports.SendMinimal(api, 11)).Id);
        var dto = Reports.Minimal(11);
        dto["adverseEvents"] = new[] { new { reportedAs = "Convulsión", isWarningSign = true } };
        var key = Guid.NewGuid().ToString();
        await Reports.Post(api.Anonymous(), dto, key);
        var urgent = (await Reports.Load(api, key)).Id;
        sent.Add(urgent);
        foreach (var id in sent)
            Assert.Equal(HttpStatusCode.Created, (await Reports.Assign(api, id, "jefe.matanzas", "medico1.matanzas")).StatusCode);

        var client = await api.As("medico1.matanzas");
        var seen = new List<Guid>();
        for (var page = 1; page <= 2; page++)
        {
            var body = await client.GetFromJsonAsync<JsonElement>($"/api/Report/reviewer?pageNumber={page}&pageSize=10");
            Assert.Equal(13, body.GetProperty("totalCount").GetInt32());
            seen.AddRange(body.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()));
        }
        Assert.Equal(urgent, seen[0]);
        Assert.Equal(sent.Take(12), seen.Skip(1));

        var eleventh = await client.GetAsync($"/api/Report/reviewer/{seen[10]}");
        Assert.Equal(HttpStatusCode.OK, eleventh.StatusCode);
    }

    [Fact]
    public async Task Every_event_must_be_assessed_and_the_retry_does_not_repeat_the_review()
    {
        var report = await Reports.SendMinimal(api, 10, "Fiebre", "Tos rara que no está en el catálogo");
        await Reports.Assign(api, report.Id);
        var client = await api.As("medico1.playa");

        var onlyFirst = new
        {
            reportId = report.Id, causality = "Possible", clinicalSignificance = "ExpectedEvent",
            clinicalMedicalReviews = new[] { new { adverseEventId = report.AdverseEvents.First().Id } }
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await Reports.PostReview(client, onlyFirst)).StatusCode);

        var key = Guid.NewGuid().ToString();
        Assert.Equal(HttpStatusCode.Created, (await Reports.PostReview(client, Reports.Review(report), key)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Reports.PostReview(client, Reports.Review(report), key)).StatusCode);
        Assert.Equal(1, await api.Db(db => db.MedicalReviews.CountAsync(m => m.MedicalReviewAssignment.AefiReportId == report.Id)));

        var done = await client.GetStringAsync("/api/Report/reviewer?state=done&pageNumber=1&pageSize=200");
        Assert.Contains(report.Id.ToString(), done);
    }

    [Fact]
    public async Task The_reviewer_completes_missing_data_and_it_is_known_who_gave_each()
    {
        var report = await Reports.SendMinimal(api);
        await Reports.Assign(api, report.Id);
        var client = await api.As("medico1.playa");
        var vaccine = await api.Db(db => db.Vaccines.Select(v => v.Id).FirstAsync());

        var response = await Reports.PostReview(client, Reports.Review(report, null,
            new { target = $"vaccination:{report.Vaccinations.Single().Id}", field = "vaccineId", value = vaccine.ToString() },
            new { target = "subject", field = "identityNumber", value = "24100100001" },
            new { target = "subject", field = "fullName", value = "No debe cambiar" },
            new { target = $"event:{report.AdverseEvents.Single().Id}", field = "severityLevel", value = "NonSerious" }));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/Report/reviewer/{report.Id}");
        Assert.Equal("P. F.", detail.GetProperty("subject").GetProperty("fullName").GetString());
        Assert.Equal("24100100001", detail.GetProperty("subject").GetProperty("identityNumber").GetString());
        var contributions = detail.GetProperty("contributions").EnumerateArray().ToList();
        Assert.Equal(3, contributions.Count);
        Assert.All(contributions, c => Assert.Equal("medico1.playa", c.GetProperty("by").GetString()));
    }

    [Fact]
    public async Task A_change_made_meanwhile_is_notified_and_nothing_is_overwritten()
    {
        var key = Guid.NewGuid().ToString();
        await Reports.Post(api.Anonymous(), Reports.Minimal(), key);
        var report = await Reports.Load(api, key);
        await Reports.Assign(api, report.Id);
        var client = await api.As("medico1.playa");
        var seen = (await client.GetFromJsonAsync<JsonElement>($"/api/Report/reviewer/{report.Id}")).GetProperty("version").GetInt32();

        await Reports.AddDetails(api, key, new { target = "subject", field = "allergies", value = "Penicilina" });

        var late = await Reports.PostReview(client, Reports.Review(report, seen));
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Contains("cambió", JsonDocument.Parse(await late.Content.ReadAsStringAsync()).RootElement.GetProperty("message").GetString());
        Assert.Equal(HttpStatusCode.Created, (await Reports.PostReview(client, Reports.Review(report, seen + 1))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await Reports.AddDetails(api, key, new { target = "subject", field = "address", value = "Calle inventada" })).StatusCode);
    }

    [Fact]
    public async Task Reassigning_takes_the_report_from_the_first_reviewer()
    {
        var report = await Reports.SendMinimal(api);
        await Reports.Assign(api, report.Id);
        Assert.Equal(HttpStatusCode.Created, (await Reports.Assign(api, report.Id)).StatusCode); // repeated click
        Assert.Equal(HttpStatusCode.Conflict, (await Reports.Assign(api, report.Id, reviewer: "medico2.playa")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Reports.Assign(api, report.Id, reviewer: "medico2.playa", action: "reassigned")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await Reports.PostReview(await api.As("medico1.playa"), Reports.Review(report))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Reports.PostReview(await api.As("medico2.playa"), Reports.Review(report))).StatusCode);
    }

    [Fact]
    public async Task The_municipal_head_sees_what_is_late()
    {
        var report = await Reports.SendMinimal(api);
        await Reports.Assign(api, report.Id);
        var client = await api.As("jefe.playa");
        const string late = "/api/Report/municipal?state=late&pageNumber=1&pageSize=200";
        Assert.DoesNotContain(report.Id.ToString(), await client.GetStringAsync(late));

        await api.Db(db => db.MedicalReviewAssignments.Where(a => a.AefiReportId == report.Id)
            .ExecuteUpdateAsync(a => a.SetProperty(x => x.AssignedAt, x => x.AssignedAt.AddDays(-8))));
        Assert.Contains(report.Id.ToString(), await client.GetStringAsync(late));
    }
}
