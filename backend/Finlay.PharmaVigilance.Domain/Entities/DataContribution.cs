namespace Finlay.PharmaVigilance.Domain.Entities;

/// <summary>
/// A piece of data added after the report was sent: which field, what value and who gave it.
/// </summary>
public class DataContribution : GuidEntity
{
    public Guid AefiReportId { get; set; }
    public AefiReport AefiReport { get; set; } = null!;

    /// <summary>Vaccination or event the field belongs to; null for the person or the report.</summary>
    public Guid? ItemId { get; set; }
    public string Field { get; set; } = null!;
    public string Value { get; set; } = null!;

    /// <summary>"Family" or the role of the staff member.</summary>
    public string Origin { get; set; } = null!;
    public string? ContributorName { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }
}
