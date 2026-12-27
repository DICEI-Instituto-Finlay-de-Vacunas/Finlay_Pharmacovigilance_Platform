using System.Globalization;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Application.Services;

/// <summary>
/// Adds data to a report that was already sent. What the family told is never replaced: only empty
/// fields are filled, except the clinical assessment, which belongs to the reviewer. Every value
/// leaves a record of who gave it.
/// </summary>
public class ReportFields(IUnitOfWork unitOfWork)
{
    private static readonly HashSet<string> FamilyFields =
    [
        "subject.address", "subject.municipalityId", "subject.currentMedications", "subject.allergies", "subject.medicalHistory",
        "subject.isPregnant", "reporter.fullName", "reporter.relationship", "reporter.phoneNumber", "reporter.email",
        "vaccination.lot", "vaccination.center", "vaccination.administrationDate", "vaccination.doseNumber",
        "event.startDate", "event.visitedDoctor", "event.wentToEmergencyRoom", "event.wasHospitalized", "event.currentStatus",
    ];

    private static readonly HashSet<string> Assessment =
        ["event.symptomId", "event.severityLevel", "event.intensity", "event.currentStatus"];

    /// <returns>True if anything changed.</returns>
    public async Task<bool> ApplyAsync(AefiReport report, IEnumerable<FieldValueDto> values, string origin, User? contributor)
    {
        var isStaff = contributor is not null;
        var changed = false;

        foreach (var dto in values)
        {
            var value = dto.Value.Trim();
            var (scope, item, itemId) = Find(report, dto.Target);
            var key = $"{scope}.{dto.Field}";

            if (value is "" or "NotReported" or "Unknown")
                continue; // "I don't know" adds nothing
            if (!isStaff && !FamilyFields.Contains(key))
                throw new ArgumentException($"El dato \"{dto.Field}\" no se puede añadir desde aquí.");

            var canReplace = isStaff && Assessment.Contains(key);
            if (!await SetAsync(item, key, value, canReplace))
                continue; // already known, or a repeated submission

            // The report is already tracked, so the new row is added through its repository.
            await unitOfWork.GetRepository<DataContribution>().CreateAsync(new DataContribution
            {
                AefiReportId = report.Id,
                ItemId = itemId,
                Field = key,
                Value = value,
                Origin = origin,
                UserId = contributor?.Id,
                ContributorName = contributor?.UserName
            });
            changed = true;
        }

        return changed;
    }

    private static (string Scope, object Item, Guid? Id) Find(AefiReport report, string target)
    {
        var parts = target.Split(':', 2);
        T Pick<T>(IEnumerable<T> items, Func<T, Guid> id) where T : BasicEntity =>
            items.FirstOrDefault(i => parts.Length == 2 && Guid.TryParse(parts[1], out var wanted) && id(i) == wanted)
            ?? throw new ArgumentException($"El reporte no tiene \"{target}\".");

        switch (parts[0])
        {
            case "subject": return ("subject", report.VaccinatedSubject, null);
            case "reporter": return ("reporter", report.Reporter, null);
            case "vaccination": var v = Pick(report.Vaccinations, x => x.Id); return ("vaccination", v, v.Id);
            case "event": var e = Pick(report.AdverseEvents, x => x.Id); return ("event", e, e.Id);
            default: throw new ArgumentException($"El reporte no tiene \"{target}\".");
        }
    }

    private async Task<bool> SetAsync(object item, string key, string value, bool canReplace)
    {
        switch (item)
        {
            case VaccinatedSubject s:
                switch (key)
                {
                    case "subject.fullName": return Text(s.FullName, value, 150, v => s.FullName = v);
                    case "subject.identityNumber":
                        if (s.IdentityNumber is not null) return false;
                        try { s.IdentityNumber = new Domain.ValueObjects.IdentityNumber(value); }
                        catch (ArgumentException) { throw new ArgumentException("Revise el carné de identidad: deben ser 11 cifras válidas."); }
                        return true;
                    case "subject.ageMonths":
                        if (s.ReportedAgeMonths is not null) return false;
                        s.ReportedAgeMonths = Number(value, 0, 1440, "edad"); return true;
                    case "subject.gender":
                        if (s.Gender != Gender.Unknown) return false;
                        s.Gender = Parse<Gender>(value); return true;
                    case "subject.isPregnant":
                        if (s.IsPregnant is not null) return false;
                        s.IsPregnant = YesNo(value); return true;
                    case "subject.municipalityId":
                        if (s.MunicipalityId is not null) return false;
                        var id = Number(value, 1, int.MaxValue, "municipio");
                        var municipality = await unitOfWork.GetRepository<Municipality>().FirstOrDefaultAsync(m => m.Id == id)
                            ?? throw new ArgumentException("Ese municipio no existe.");
                        s.MunicipalityId = municipality.Id; s.ProvinceId = municipality.ProvinceId; return true;
                    case "subject.address": return Text(s.Address, value, 250, v => s.Address = v);
                    case "subject.phoneNumber": return Text(s.PhoneNumber, value, 20, v => s.PhoneNumber = v);
                    case "subject.email": return Text(s.Email, value, 100, v => s.Email = v);
                    case "subject.currentMedications": return Text(s.CurrentMedications, value, 250, v => s.CurrentMedications = v);
                    case "subject.allergies": return Text(s.Allergies, value, 250, v => s.Allergies = v);
                    case "subject.medicalHistory": return Text(s.MedicalHistory, value, 400, v => s.MedicalHistory = v);
                }
                break;

            case Reporter r:
                switch (key)
                {
                    case "reporter.fullName": return Text(r.FullName, value, 150, v => r.FullName = v);
                    case "reporter.phoneNumber": return Text(r.PhoneNumber, value, 20, v => r.PhoneNumber = v);
                    case "reporter.email": return Text(r.Email, value, 100, v => r.Email = v);
                    case "reporter.relationship":
                        if (r.ReporterRelationship != ReporterRelationship.NotReported) return false;
                        r.ReporterRelationship = Parse<ReporterRelationship>(value); return true;
                }
                break;

            case Vaccination v:
                switch (key)
                {
                    case "vaccination.vaccineId":
                        if (v.VaccineId is not null) return false;
                        var vaccineId = Id(value);
                        if (!await unitOfWork.GetRepository<Vaccine>().GetAllByItems(x => x.Id == vaccineId).AnyAsync())
                            throw new ArgumentException("Esa vacuna ya no está en el catálogo.");
                        v.VaccineId = vaccineId; return true;
                    case "vaccination.lot":
                        if (v.LotId is not null) return false;
                        return Text(v.ReportedLot, value, 50, x => v.ReportedLot = x);
                    case "vaccination.center":
                        if (v.VaccinationCenterId is not null) return false;
                        return Text(v.ReportedCenter, value, 150, x => v.ReportedCenter = x);
                    case "vaccination.administrationDate":
                        if (v.AdministrationDate is not null && v.DatePrecision == DatePrecision.Exact) return false;
                        v.AdministrationDate = Date(value); v.DatePrecision = DatePrecision.Exact; return true;
                    case "vaccination.doseNumber":
                        if (v.DoseNumber != DoseNumber.NotReported) return false;
                        v.DoseNumber = Parse<DoseNumber>(value); return true;
                    case "vaccination.site":
                        if (v.Site != AdministrationSite.NotReported) return false;
                        v.Site = Parse<AdministrationSite>(value); return true;
                }
                break;

            case AdverseEvent e:
                switch (key)
                {
                    case "event.symptomId":
                        var symptomId = Id(value);
                        if (e.SymptomId == symptomId || (e.SymptomId is not null && !canReplace)) return false;
                        if (!await unitOfWork.GetRepository<Symptom>().GetAllByItems(x => x.Id == symptomId).AnyAsync())
                            throw new ArgumentException("Ese síntoma ya no está en el catálogo.");
                        e.SymptomId = symptomId; return true;
                    case "event.severityLevel":
                        var severity = Parse<SeverityLevel>(value);
                        if (e.SeverityLevel == severity || (e.SeverityLevel != SeverityLevel.NotReported && !canReplace)) return false;
                        e.SeverityLevel = severity; return true;
                    case "event.intensity":
                        var intensity = Parse<Intensity>(value);
                        if (e.Intensity == intensity || (e.Intensity != Intensity.NotReported && !canReplace)) return false;
                        e.Intensity = intensity; return true;
                    case "event.currentStatus":
                        var status = Parse<PatientStatus>(value);
                        if (e.CurrentStatus == status || (e.CurrentStatus != PatientStatus.Unknown && !canReplace)) return false;
                        e.CurrentStatus = status; return true;
                    case "event.startDate":
                        if (e.StartDate is not null) return false;
                        e.StartDate = Date(value); return true;
                    case "event.finishDate":
                        if (e.FinishDate is not null) return false;
                        e.FinishDate = Date(value); return true;
                    case "event.deathDate":
                        if (e.DeathDate is not null) return false;
                        e.DeathDate = Date(value); return true;
                    case "event.description": return Text(e.Description, value, 800, x => e.Description = x);
                    case "event.visitedDoctor": return Flag(e.VisitedDoctor, value, x => e.VisitedDoctor = x);
                    case "event.wentToEmergencyRoom": return Flag(e.WentToEmergencyRoom, value, x => e.WentToEmergencyRoom = x);
                    case "event.wasHospitalized": return Flag(e.WasHospitalized, value, x => e.WasHospitalized = x);
                    case "event.permanentDisability": return Flag(e.PermanentDisability, value, x => e.PermanentDisability = x);
                    case "event.anomaly": return Flag(e.Anomaly, value, x => e.Anomaly = x);
                    case "event.resultedInDeath": return Flag(e.ResultedInDeath, value, x => e.ResultedInDeath = x);
                }
                break;
        }

        throw new ArgumentException($"El dato \"{key}\" no existe.");
    }

    private static bool Text(string? current, string value, int max, Action<string> set)
    {
        if (!string.IsNullOrWhiteSpace(current)) return false;
        if (value.Length > max) throw new ArgumentException($"El texto es demasiado largo (máximo {max} letras).");
        set(value);
        return true;
    }

    private static bool Flag(bool? current, string value, Action<bool> set)
    {
        if (current is not null) return false;
        set(YesNo(value));
        return true;
    }

    private static bool YesNo(string value) =>
        bool.TryParse(value, out var result) ? result : throw new ArgumentException("Responda sí o no.");

    private static int Number(string value, int min, int max, string name) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max
            ? n : throw new ArgumentException($"Revise el dato: {name}.");

    private static Guid Id(string value) =>
        Guid.TryParse(value, out var id) ? id : throw new ArgumentException("Elija una opción de la lista.");

    private static DateTime Date(string value)
    {
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new ArgumentException("Revise la fecha.");
        if (date > Helpers.CubaTime.Today)
            throw new ArgumentException("La fecha no puede ser posterior a hoy.");
        return date;
    }

    private static T Parse<T>(string value) where T : struct, System.Enum =>
        System.Enum.TryParse<T>(value, true, out var result) && System.Enum.IsDefined(result)
            ? result : throw new ArgumentException("Elija una opción de la lista.");
}
