using System.Linq.Expressions;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Application.Services;

/// <summary>Rules shared by lists, dashboards and notices, so that they never disagree.</summary>
public static class ReportRules
{
    /// <summary>Seen first and with the shortest deadline.</summary>
    public static readonly Expression<Func<AefiReport, bool>> IsUrgent = r =>
        r.AdverseEvents.Any(e => e.IsWarningSign || e.SeverityLevel == SeverityLevel.Serious || e.CurrentStatus == PatientStatus.Fatal);

    /// <summary>The municipality of the person, or the one an administrator sent the report to.</summary>
    public static Expression<Func<AefiReport, bool>> InMunicipality(int municipalityId) => r =>
        r.VaccinatedSubject.MunicipalityId == municipalityId
        || r.Alerts.Any(a => a.IsActive && a.SectionResponsible.MunicipalityId == municipalityId);

    public static DateTime DueAt(DateTime assignedAt, bool isUrgent) =>
        isUrgent ? assignedAt.AddHours(24) : assignedAt.AddDays(7);

    /// <summary>A report waiting this long for a reviewer counts as late.</summary>
    public static DateTime AssignBefore(DateTime receivedAt, bool isUrgent) =>
        isUrgent ? receivedAt.AddHours(24) : receivedAt.AddDays(3);
}
