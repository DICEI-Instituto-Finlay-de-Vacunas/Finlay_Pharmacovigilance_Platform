using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Domain.Entities;

public class MedicalReview : GuidEntity
{
    /// <summary>Repeating the same submission returns the review already stored.</summary>
    public string? IdempotencyKey { get; set; }

    public Guid MedicalReviewAssignmentId { get; set; }
    public ClinicalSignificance ClinicalSignificance { get; set; }
    public CausalityLevel Causality { get; set; }
    public DateTime ReviewedAt { get; set; }

    public MedicalReviewAssignment MedicalReviewAssignment { get; set; } = null!;
}