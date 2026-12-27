using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Application.DTO;

/// <summary>What anybody with the code can see: only how far the report has got.</summary>
public class ReportStatusPublicDto
{
    public required string NotificationNumber { get; set; }
    public required ReportStatus Status { get; set; }
    public required DateTime ReceivedAt { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class ReportListFilter
{
    /// <summary>open, done, all; and for a municipal head also unassigned, assigned and late.</summary>
    public string? State { get; set; }
    [System.ComponentModel.DataAnnotations.StringLength(100, ErrorMessage = "Busque con menos letras.")]
    public string? Search { get; set; }
    public bool Urgent { get; set; }
    public string? VaccineName { get; set; }
}

/// <summary>A line in the lists of reviewers, municipal heads and administrators.</summary>
public class ReportListItemDto
{
    public required Guid Id { get; set; }
    public required string NotificationNumber { get; set; }
    public required int Version { get; set; }
    public required ReportStatus Status { get; set; }
    public required ReportSource Source { get; set; }
    public required DateTime ReceivedAt { get; set; }
    public string? PatientName { get; set; }
    public int? AgeMonths { get; set; }
    public required Gender Gender { get; set; }
    public string? MunicipalityName { get; set; }
    public string? ProvinceName { get; set; }
    public required List<string?> Vaccines { get; set; }
    public required List<string?> Events { get; set; }
    public required bool IsUrgent { get; set; }
    public required bool PrefersCall { get; set; }
    public required bool SenderVerified { get; set; }
    public string? ReviewerName { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? DueAt { get; set; }
    public bool IsLate { get; set; }
}

public class ReportDetailDto
{
    public required Guid Id { get; set; }
    public required string NotificationNumber { get; set; }
    public required int Version { get; set; }
    public required ReportStatus Status { get; set; }
    public required ReportSource Source { get; set; }
    public required DateTime ReportDate { get; set; }
    public required DateTime ReceivedAt { get; set; }
    public string? Narrative { get; set; }
    public required bool PrefersCall { get; set; }
    public required bool SenderVerified { get; set; }
    public required bool IsUrgent { get; set; }
    public required SubjectDetail Subject { get; set; }
    public required ReporterDetail Reporter { get; set; }
    public required List<VaccinationDetail> Vaccinations { get; set; }
    public required List<EventDetail> Events { get; set; }
    public required List<ContributionDto> Contributions { get; set; }
    public AssignmentDetail? Assignment { get; set; }
    public ReviewDetail? Review { get; set; }

    public record SubjectDetail(string? FullName, string? IdentityNumber, int? AgeMonths, Gender Gender, bool? IsPregnant,
        int? MunicipalityId, string? MunicipalityName, string? ProvinceName, string? Address, string? PhoneNumber,
        string? Email, string? CurrentMedications, string? Allergies, string? MedicalHistory);

    public record ReporterDetail(string? FullName, ReporterRelationship Relationship, string? PhoneNumber, string? Email,
        string? ProfessionalLicense, string? Institution);

    public record VaccinationDetail(Guid Id, Guid? VaccineId, string? VaccineName, string? ReportedVaccine,
        DateTime? AdministrationDate, DatePrecision DatePrecision, string? Lot, DoseNumber DoseNumber,
        AdministrationSite Site, string? Center);

    public record EventDetail(Guid Id, string? ReportedAs, bool IsWarningSign, Guid? SymptomId, string? SymptomName,
        string? Description, DateTime? StartDate, DateTime? FinishDate, PatientStatus CurrentStatus, Intensity Intensity,
        SeverityLevel SeverityLevel, bool? VisitedDoctor, bool? WentToEmergencyRoom, bool? WasHospitalized,
        bool? PermanentDisability, bool? Anomaly, bool? ResultedInDeath, DateTime? DeathDate,
        string? LaboratoryResults, string? MedDRACode, string? RetClassification);

    public record AssignmentDetail(Guid ReviewerId, string? ReviewerName, DateTime AssignedAt, DateTime DueAt,
        bool IsLate, ReviewAssignmentStatus Status);

    public record ReviewDetail(CausalityLevel Causality, ClinicalSignificance ClinicalSignificance, DateTime ReviewedAt);

    public record ContributionDto(Guid? ItemId, string Field, string Value, string Origin, string? By, DateTime At);
}

public class RouteReportDto
{
    public Guid SectionResponsibleId { get; set; }
}
