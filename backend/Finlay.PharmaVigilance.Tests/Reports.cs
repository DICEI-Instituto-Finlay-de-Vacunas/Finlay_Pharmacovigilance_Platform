using System.Net.Http.Json;
using System.Text.Json;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Tests;

/// <summary>Invented reports for the tests.</summary>
public static class Reports
{
    private static int _next = 100;

    /// <summary>Sends a report as a family would and returns it as stored.</summary>
    public static async Task<AefiReport> Send(ApiFixture api, int provinceId = 5, int municipalityId = 10, string? identityNumber = null)
    {
        var response = await Post(api.Anonymous(), await Full(api, provinceId, municipalityId, identityNumber), Guid.NewGuid().ToString());
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        var number = JsonDocument.Parse(body).RootElement.GetProperty("data").GetProperty("notificationNumber").GetString();
        return await api.Db(db => db.AefiReport.Include(r => r.AdverseEvents).SingleAsync(r => r.NotificationNumber == number));
    }

    public static Task<HttpResponseMessage> Post(HttpClient client, object report, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/Report/createPublic") { Content = JsonContent.Create(report) };
        request.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(request);
    }

    public static async Task<object> Full(ApiFixture api, int provinceId, int municipalityId, string? identityNumber = null)
    {
        var lot = await api.Db(db => db.Lots.OrderBy(l => l.LotNumber).FirstAsync());
        var center = await api.Db(db => db.VaccinationCenters.FirstAsync());
        var symptom = await api.Db(db => db.Symptoms.FirstAsync(s => s.Name == "Fiebre"));
        var ci = identityNumber ?? $"200101{Interlocked.Increment(ref _next):D5}";
        return new
        {
            token = "prueba",
            reportDate = DateTime.UtcNow.AddDays(-1).ToString("s"),
            vaccinatedSubject = new
            {
                fullName = "Persona Ficticia", identityNumber = ci, gender = "Male",
                provinceId, municipalityId, email = "paciente@ejemplo.test"
            },
            vaccinations = new[]
            {
                new
                {
                    vaccineId = lot.VaccineId, lotId = lot.Id, site = "LeftThigh", doseNumber = "Primera",
                    administrationDate = DateTime.UtcNow.AddDays(-3).ToString("yyyy-MM-dd"), vaccinationCenterId = center.Id
                }
            },
            adverseEvents = new[]
            {
                new
                {
                    startDate = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-dd"), description = "Dato ficticio",
                    visitedDoctor = false, wentToEmergencyRoom = false, permanentDisability = false, wasHospitalized = false,
                    anomaly = false, noComplications = true, resultedInDeath = false,
                    currentStatus = "Recovering", intensity = "Mild", severityLevel = "NonSerious", symptomId = symptom.Id
                }
            },
            reporter = new
            {
                fullName = "Notificador Ficticio", reporterRelationship = "Parent",
                identityNumber = $"850101{Interlocked.Increment(ref _next):D5}", gender = "Female",
                provinceId, municipalityId, phoneNumber = "50000000", email = "familia@ejemplo.test"
            }
        };
    }

    public static async Task<HttpResponseMessage> Assign(ApiFixture api, Guid reportId, string head = "jefe.playa",
        string reviewer = "medico1.playa", string action = "create")
    {
        var reviewerId = await api.Db(db => db.MedicalReviewers.Where(r => r.User.UserName == reviewer).Select(r => r.Id).SingleAsync());
        return await (await api.As(head)).PostAsJsonAsync($"/api/MedicalReviewAssignment/{action}", new
        {
            medicalReviewerId = reviewerId,
            aefiReportId = reportId
        });
    }

    /// <summary>What a family has to answer, and nothing else.</summary>
    public static Dictionary<string, object?> Minimal(int? municipalityId = 10, params string[] events) => new()
    {
        ["reportDate"] = DateTime.UtcNow.ToString("O"),
        ["vaccinatedSubject"] = new { fullName = "P. F.", ageMonths = 26, gender = "Female", municipalityId },
        ["vaccinations"] = new[] { new { id = Guid.NewGuid(), reportedVaccine = "No sabe cuál", datePrecision = "NotReported" } },
        ["adverseEvents"] = (events.Length > 0 ? events : ["Fiebre"]).Select(e => new { id = Guid.NewGuid(), reportedAs = e }).ToArray(),
        ["reporter"] = new { phoneNumber = $"5{Interlocked.Increment(ref _next):D7}" }
    };

    public static async Task<AefiReport> SendMinimal(ApiFixture api, int? municipalityId = 10, params string[] events)
    {
        var key = Guid.NewGuid().ToString();
        var response = await Post(api.Anonymous(), Minimal(municipalityId, events), key);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await Load(api, key);
    }

    public static Task<AefiReport> Load(ApiFixture api, string key) => api.Db(db => db.AefiReport.AsNoTracking()
        .Include(r => r.AdverseEvents).Include(r => r.Vaccinations).Include(r => r.VaccinatedSubject).Include(r => r.Reporter)
        .Include(r => r.Alerts).Include(r => r.Contributions).SingleAsync(r => r.IdempotencyKey == key));

    public static object Review(AefiReport report, int? version = null, params object[] completions) => new
    {
        reportId = report.Id,
        version,
        causality = "Possible",
        clinicalSignificance = "ExpectedEvent",
        completions,
        clinicalMedicalReviews = report.AdverseEvents.Select(e => new { adverseEventId = e.Id, laboratoryResults = "ficticio" })
    };

    public static Task<HttpResponseMessage> PostReview(HttpClient client, object review, string? key = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/MedicalReview") { Content = JsonContent.Create(review) };
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString());
        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> AddDetails(ApiFixture api, string key, params object[] fields)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/Report/complement") { Content = JsonContent.Create(new { fields }) };
        request.Headers.Add("Idempotency-Key", key);
        return api.Anonymous().SendAsync(request);
    }
}
