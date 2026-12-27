using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Domain.Entities;

public class AdverseEvent : GuidEntity
{
    public DateTime? StartDate { get; set; }
    public DateTime? FinishDate { get; set; }

    public string? Description { get; set; }

    public bool? VisitedDoctor { get; set; }
    public bool? WentToEmergencyRoom { get; set; }
    public bool? PermanentDisability { get; set; }
    public bool? Anomaly { get; set; }
    public bool? WasHospitalized { get; set; }
    public bool? ResultedInDeath { get; set; }
    public bool? NoComplications { get; set; }
    public DateTime? DeathDate { get; set; }
    public PatientStatus CurrentStatus { get; set; } = PatientStatus.Unknown;
    public Intensity Intensity { get; set; } = Intensity.NotReported;
    public SeverityLevel SeverityLevel { get; set; } = SeverityLevel.NotReported;


    public string? LaboratoryResults { get; set; }

    public string? MedDRACode { get; set; } = null!;
    public string? RetClassification { get; set; } = null!;



    public Guid AefiReportId { get; set; }
    public AefiReport AefiReport { get; set; } = null!;
    // public ICollection<AdverseEventSymptom> AdverseEventSymptoms { get; set; } = new List<AdverseEventSymptom>();

    public Guid? SymptomId { get; set; }
    public Symptom? Symptom { get; set; }

    // What the person chose or wrote, before anyone codes it.
    public string? ReportedAs { get; set; }

    // A sign for which the form tells the person to seek care first.
    public bool IsWarningSign { get; set; }



    public ReportPriority GetPriority()
    {
        // Prioridad alta: evento serio o criterios de peligro
        if (IsWarningSign || SeverityLevel == SeverityLevel.Serious || CurrentStatus == PatientStatus.Fatal)
            return ReportPriority.High;

        // Prioridad media: no serio pero intensidad severa o paciente no recuperado
        if (Intensity == Intensity.Severe ||
            CurrentStatus == PatientStatus.NotRecovered ||
            CurrentStatus == PatientStatus.RecoveredWithSequelae)
            return ReportPriority.Medium;

        // Prioridad baja: resto de casos
        return ReportPriority.Low;
    }
}