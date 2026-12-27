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

public class RecoveryRequestedEvent
{
    public Guid UserId { get; set; }
}

/// <summary>Somebody else created the link: the owner of the account has to know.</summary>
public class RecoveryLinkCreatedEvent
{
    public Guid UserId { get; set; }
    public string CreatedBy { get; set; } = null!;
}

public class ReviewerRegisteredEvent
{
    public Guid UserId { get; set; }
}
