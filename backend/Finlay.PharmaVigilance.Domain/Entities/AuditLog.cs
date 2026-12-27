namespace Finlay.PharmaVigilance.Domain.Entities;

/// <summary>
/// Who saw or changed what, and when. The platform only adds rows; nothing in it changes or deletes
/// them. The person is kept by name, so the trail still says who it was if the account is deleted.
/// </summary>
public class AuditLog : GuidEntity
{
    /// <summary>Null for a family or for the platform itself.</summary>
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }

    /// <summary>Report it is about, if any.</summary>
    public Guid? AefiReportId { get; set; }

    /// <summary>Added, Modified, Deleted, Viewed, or what happened to an account (see AuditActions).</summary>
    public string Action { get; set; } = null!;
    public string EntityName { get; set; } = null!;
    public Guid? EntityId { get; set; }

    /// <summary>Names of the changed fields, without their values.</summary>
    public string? Details { get; set; }

    /// <summary>Only what changed. Encrypted.</summary>
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }

    /// <summary>Only of the staff.</summary>
    public string? IpAddress { get; set; }
}

public static class AuditActions
{
    public const string Viewed = "Viewed";
    public const string SignedIn = "SignedIn";
    public const string SignInFailed = "SignInFailed";
    public const string SignedOut = "SignedOut";
    public const string SessionStolen = "SessionStolen";
    public const string PasswordChanged = "PasswordChanged";
    public const string LinkCreated = "LinkCreated";
    public const string AccountDeleted = "AccountDeleted";
}
