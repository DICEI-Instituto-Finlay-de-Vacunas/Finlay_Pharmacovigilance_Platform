namespace Finlay.PharmaVigilance.Domain.Entities;

/// <summary>
/// Keeps a session open. Each use replaces it with another one of the same family; the family is the
/// session of one person on one device.
/// </summary>
public class RefreshToken : GuidEntity
{
    /// <summary>SHA-256 of the token; the token itself is only in the browser.</summary>
    public string Token { get; set; } = null!;

    public Guid FamilyId { get; set; }
    public DateTime SessionStartedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public bool Revoked { get; set; }
    public Guid? ReplacedById { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}
