namespace Finlay.PharmaVigilance.Application.DTO;

/// <summary>Who did what with a report. By is null for the family or the platform itself; it never carries values.</summary>
public record TrailItemDto(DateTime At, string? By, string Action, string What, string? Fields);
