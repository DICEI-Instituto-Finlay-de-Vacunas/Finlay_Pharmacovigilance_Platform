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
            aefiReportId = reportId,
            assignedAt = DateTime.UtcNow.AddHours(-6).ToString("s")
        });
    }

    public static object Review(AefiReport report) => new
    {
        reportId = report.Id,
        causality = "Possible",
        clinicalSignificance = "ExpectedEvent",
        reviewedAt = DateTime.UtcNow.AddHours(-6).ToString("s"),
        clinicalMedicalReviews = report.AdverseEvents.Select(e => new { adverseEventId = e.Id, laboratoryResults = "ficticio" })
    };
}
