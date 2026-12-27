using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Domain.Entities;


public class AefiReport : GuidEntity
{
    public DateTime ReportDate { get; set; }
    public ReportStatus Status { get; set; }
    public string NotificationNumber { get; set; } = null!;
    public bool isMedicalReport { get; set; }
    public string IdempotencyKey { get; set; } = null!;

    /// <summary>What the person told, word for word.</summary>
    public string? Narrative { get; set; }

    public ReportSource Source { get; set; } = ReportSource.Web;

    /// <summary>The person would rather tell it on the phone.</summary>
    public bool PrefersCall { get; set; }

    /// <summary>False when it arrived without a verified captcha (service down) and passed the stricter limits.</summary>
    public bool SenderVerified { get; set; } = true;

    /// <summary>Staff member who typed a report received on paper or by phone.</summary>
    public Guid? CreatedByUserId { get; set; }

    /// <summary>Grows with every change to the data, so that nobody overwrites what they have not seen.</summary>
    public int Version { get; set; } = 1;

    public ICollection<DataContribution> Contributions { get; set; } = new List<DataContribution>();

    public Guid ReporterId { get; set; }
    public Guid VaccinatedSubjectId { get; set; }

    public Reporter Reporter { get; set; } = null!;

    public VaccinatedSubject VaccinatedSubject { get; set; } = null!;


    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<AdverseEvent> AdverseEvents { get; set; } = new List<AdverseEvent>();
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
    public ICollection<MedicalReviewAssignment> MedicalReviewAssignments { get; set; } = new List<MedicalReviewAssignment>();


    public ReportPriority Priority =>
        AdverseEvents.Any()
            ? AdverseEvents.Max(ae => ae.GetPriority())
            : ReportPriority.Low;
}