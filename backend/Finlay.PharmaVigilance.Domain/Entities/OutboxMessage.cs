namespace Finlay.PharmaVigilance.Domain.Entities;

/// <summary>
/// A pending notice. It is stored in the same operation as the change that causes it, so neither
/// a restart nor a power cut can lose it.
/// </summary>
public class OutboxMessage : GuidEntity
{
    public string Type { get; set; } = null!;
    public string Payload { get; set; } = null!;
    public DateTime OccurredAtUtc { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}
