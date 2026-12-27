using System.Text.Json;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Infrastructure.Initializer;

/// <summary>
/// The invented cases of the workshop (docs/talleres/farmacovigilancia). Each pair of participants has
/// a municipality of its own, with the same cases, so that nobody touches the work of the others.
/// </summary>
public sealed record PracticeCases(int FirstMunicipality, List<PracticeCases.Case> Cases)
{
    public sealed record Case(
        string Key, string Person, int AgeMonths, Gender Gender, List<string> Events, string Narrative, double ReceivedHoursAgo,
        List<string>? WarningSigns, string? Vaccine, int? VaccinatedDaysAgo, string? AssignedTo);

    public const int MaxPairs = 40;

    public static PracticeCases Read()
    {
        using var file = typeof(PracticeCases).Assembly.GetManifestResourceStream("practice-cases.json")!;
        return JsonSerializer.Deserialize<PracticeCases>(file, new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        })!;
    }

    /// <summary>A phone that nobody has, different for each pair: with the same one they would look repeated.</summary>
    public static string Phone(int pair, int last) => $"5000{pair:00}{last:00}";

    public async Task CreateAsync(
        FinlayDbContext context, IReportCommandService reports, int pair, SectionResponsible head, IReadOnlyDictionary<string, MedicalReviewer> doctors)
    {
        var now = CubaTime.Now;
        var created = new List<(Case Case, Guid Id)>();
        foreach (var c in Cases)
        {
            var vaccine = c.Vaccine is null ? null : await context.Vaccines.FirstAsync(v => v.Name == c.Vaccine);
            var saved = await reports.CreatePublicReportAsync(new PublicAefiReportDto
            {
                Narrative = c.Narrative,
                VaccinatedSubject = new() { FullName = c.Person, AgeMonths = c.AgeMonths, Gender = c.Gender, MunicipalityId = head.MunicipalityId },
                Vaccinations =
                [
                    new()
                    {
                        VaccineId = vaccine?.Id,
                        ReportedVaccine = vaccine?.Name ?? "No sabe cuál",
                        AdministrationDate = c.VaccinatedDaysAgo is { } days ? now.Date.AddDays(-days) : null,
                        DatePrecision = c.VaccinatedDaysAgo is null ? DatePrecision.Approximate : DatePrecision.Exact
                    }
                ],
                AdverseEvents = [.. (c.WarningSigns ?? []).Select(e => new AdverseEventDto { ReportedAs = e, IsWarningSign = true }),
                    .. c.Events.Select(e => new AdverseEventDto { ReportedAs = e })],
                // The two reports of the same person come from the same phone.
                Reporter = new() { PhoneNumber = Phone(pair, Cases.FindIndex(x => x.Person == c.Person) + 1) }
            }, Guid.NewGuid().ToString(), senderVerified: true);
            created.Add((c, saved.Id));

            if (c.AssignedTo is null)
                continue;
            context.Set<MedicalReviewAssignment>().Add(new MedicalReviewAssignment
            {
                AefiReportId = saved.Id,
                MedicalReviewerId = doctors[c.AssignedTo].Id,
                SectionResponsibleId = head.Id,
                AssignedAt = now.AddHours(1 - c.ReceivedHoursAgo),
                Status = ReviewAssignmentStatus.Pending
            });
            (await context.AefiReport.FirstAsync(r => r.Id == saved.Id)).Status = ReportStatus.UnderReview;
            await context.SaveChangesAsync();
        }

        // Saving always writes the time of now, and one of the cases has to be late.
        foreach (var (c, id) in created)
        {
            var received = now.AddHours(-c.ReceivedHoursAgo);
            await context.AefiReport.Where(r => r.Id == id).ExecuteUpdateAsync(r => r
                .SetProperty(x => x.CreatedAt, received).SetProperty(x => x.ReportDate, received));
        }
    }
}
