namespace Finlay.PharmaVigilance.Domain.Events;

// Notices waiting to be sent. They hold identifiers, not personal data: the address is looked up
// when they are sent.

public class ReportReceivedEvent
{
    public Guid SectionResponsibleId { get; set; }
    public string ReportNumber { get; set; } = null!;
}

public class ReviewerAssignedEvent
{
    public Guid MedicalReviewerId { get; set; }
    public string ReportNumber { get; set; } = null!;
}

public class ReviewLateEvent
{
    public Guid SectionResponsibleId { get; set; }
    public string ReportNumber { get; set; } = null!;
}

public class ReviewerRegisteredEvent
{
    public Guid UserId { get; set; }
}
