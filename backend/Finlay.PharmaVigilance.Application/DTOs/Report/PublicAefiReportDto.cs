using System.ComponentModel.DataAnnotations;
using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Application.DTO;

/// <summary>
/// A report as told by a family or typed by a reviewer. Only a way to contact is required: what is
/// not known is left out and stored as "not reported", never filled with a guess.
/// </summary>
public class PublicAefiReportDto
{
    [StringLength(20_000)]
    public string? Token { get; set; }

    /// <summary>Hidden from people in the form; only automatic senders fill it.</summary>
    [StringLength(500)]
    public string? Website { get; set; }

    /// <summary>When it was written on the phone, which may be long before it is sent.</summary>
    public DateTime? ReportDate { get; set; }

    [StringLength(2000, ErrorMessage = "El texto es demasiado largo (máximo 2000 letras).")]
    public string? Narrative { get; set; }

    public bool PrefersCall { get; set; }

    public VaccinatedSubjectDto VaccinatedSubject { get; set; } = new();

    [MaxLength(10, ErrorMessage = "Son demasiadas vacunas en un mismo reporte.")]
    public List<VaccinationDto> Vaccinations { get; set; } = new();

    [MaxLength(30, ErrorMessage = "Son demasiados síntomas en un mismo reporte.")]
    public List<AdverseEventDto> AdverseEvents { get; set; } = new();

    [Required(ErrorMessage = "Falta un teléfono o un correo para poder contactar.")]
    public ReporterDto Reporter { get; set; } = null!;
}

/// <summary>A report received on paper or by phone.</summary>
public class StaffReportDto : PublicAefiReportDto
{
    public ReportSource Source { get; set; } = ReportSource.Paper;
}

public class VaccinatedSubjectDto
{
    [StringLength(150, ErrorMessage = "El nombre es demasiado largo.")]
    public string? FullName { get; set; }
    public string? IdentityNumber { get; set; }

    [Range(0, 1440, ErrorMessage = "Revise la edad.")]
    public int? AgeMonths { get; set; }
    public Gender? Gender { get; set; }
    public bool? IsPregnant { get; set; }
    public int? ProvinceId { get; set; }
    public int? MunicipalityId { get; set; }

    [StringLength(250, ErrorMessage = "La dirección es demasiado larga.")]
    public string? Address { get; set; }

    [StringLength(20, ErrorMessage = "Revise el teléfono.")]
    public string? PhoneNumber { get; set; }

    [StringLength(100, ErrorMessage = "Revise el correo.")]
    public string? Email { get; set; }

    [StringLength(250, ErrorMessage = "El texto de medicamentos es demasiado largo.")]
    public string? CurrentMedications { get; set; }

    [StringLength(250, ErrorMessage = "El texto de alergias es demasiado largo.")]
    public string? Allergies { get; set; }

    [StringLength(400, ErrorMessage = "El texto de enfermedades es demasiado largo.")]
    public string? MedicalHistory { get; set; }
}

public class ReporterDto
{
    [StringLength(150, ErrorMessage = "El nombre es demasiado largo.")]
    public string? FullName { get; set; }
    public ReporterRelationship? ReporterRelationship { get; set; }
    public string? IdentityNumber { get; set; }
    public Gender? Gender { get; set; }
    public int? ProvinceId { get; set; }
    public int? MunicipalityId { get; set; }

    [RegularExpression(@"^[0-9+()\-\s.]{5,20}$", ErrorMessage = "Revise el teléfono: solo números.")]
    public string? PhoneNumber { get; set; }

    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Revise el correo: le falta algo.")]
    [StringLength(100, ErrorMessage = "Revise el correo.")]
    public string? Email { get; set; }

    [StringLength(30, ErrorMessage = "Revise el registro profesional.")]
    public string? ProfessionalLicense { get; set; }

    [StringLength(100, ErrorMessage = "El nombre de la institución es demasiado largo.")]
    public string? Institution { get; set; }
}

public class VaccinationDto
{
    /// <summary>Chosen by the phone, so that details can be added later even if it was offline.</summary>
    public Guid? Id { get; set; }
    public Guid? VaccineId { get; set; }

    /// <summary>The name the person saw or wrote. Kept even if the catalog changes.</summary>
    [StringLength(150, ErrorMessage = "El nombre de la vacuna es demasiado largo.")]
    public string? ReportedVaccine { get; set; }
    public DateTime? AdministrationDate { get; set; }
    public DatePrecision? DatePrecision { get; set; }
    public Guid? LotId { get; set; }

    [StringLength(50, ErrorMessage = "El lote es demasiado largo.")]
    public string? ReportedLot { get; set; }
    public AdministrationSite? Site { get; set; }
    public DoseNumber? DoseNumber { get; set; }
    public Guid? VaccinationCenterId { get; set; }

    [StringLength(150, ErrorMessage = "El nombre del centro es demasiado largo.")]
    public string? ReportedCenter { get; set; }
}

public class AdverseEventDto
{
    public Guid? Id { get; set; }
    public Guid? SymptomId { get; set; }

    /// <summary>What the person chose or wrote, in their words.</summary>
    [StringLength(150, ErrorMessage = "El síntoma es demasiado largo.")]
    public string? ReportedAs { get; set; }
    public bool IsWarningSign { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FinishDate { get; set; }

    [StringLength(800, ErrorMessage = "La descripción es demasiado larga.")]
    public string? Description { get; set; }
    public bool? VisitedDoctor { get; set; }
    public bool? WentToEmergencyRoom { get; set; }
    public bool? PermanentDisability { get; set; }
    public bool? WasHospitalized { get; set; }
    public bool? Anomaly { get; set; }
    public bool? NoComplications { get; set; }
    public bool? ResultedInDeath { get; set; }
    public DateTime? DeathDate { get; set; }
    public PatientStatus? CurrentStatus { get; set; }
    public Intensity? Intensity { get; set; }
    public SeverityLevel? SeverityLevel { get; set; }
}

/// <summary>One field added after sending. Target: "subject", "reporter", "vaccination:{id}" or "event:{id}".</summary>
public class FieldValueDto
{
    [Required, StringLength(60)]
    public string Target { get; set; } = null!;
    [Required, StringLength(60)]
    public string Field { get; set; } = null!;
    [Required, StringLength(2000, ErrorMessage = "El texto es demasiado largo.")]
    public string Value { get; set; } = null!;
}

public class ComplementDto
{
    [Required, MinLength(1), MaxLength(60)]
    public List<FieldValueDto> Fields { get; set; } = new();
}
