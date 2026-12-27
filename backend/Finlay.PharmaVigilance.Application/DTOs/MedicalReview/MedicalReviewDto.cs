using System.ComponentModel.DataAnnotations;
using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Application.DTO;

public class MedicalReviewDto
{
    [Required(ErrorMessage = "Falta el reporte.")]
    public Guid ReportId { get; set; }

    /// <summary>Version of the report the reviewer was looking at, perhaps offline.</summary>
    public int? Version { get; set; }

    [Required(ErrorMessage = "Falta la relevancia clínica.")]
    public ClinicalSignificance? ClinicalSignificance { get; set; }

    [Required(ErrorMessage = "Falta la causalidad.")]
    public CausalityLevel? Causality { get; set; }

    /// <summary>When it was written, if it was offline.</summary>
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Missing data that the reviewer found out.</summary>
    [MaxLength(200)]
    public List<FieldValueDto> Completions { get; set; } = new();

    [Required(ErrorMessage = "Falta evaluar los síntomas.")]
    [MinLength(1, ErrorMessage = "Falta evaluar los síntomas."), MaxLength(30)]
    public List<ClinicalMedicalReviewDto> ClinicalMedicalReviews { get; set; } = new();
}

public class ClinicalMedicalReviewDto
{
    public Guid AdverseEventId { get; set; }

    [StringLength(300, ErrorMessage = "El texto de laboratorio es demasiado largo (máximo 300 letras).")]
    public string? LaboratoryResults { get; set; }

    [StringLength(200, ErrorMessage = "El código MedDRA es demasiado largo.")]
    public string? MedDRACode { get; set; }

    [StringLength(200, ErrorMessage = "La clasificación es demasiado larga.")]
    public string? RetClassification { get; set; }
}
