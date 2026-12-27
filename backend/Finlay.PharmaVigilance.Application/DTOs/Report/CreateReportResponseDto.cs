namespace Finlay.PharmaVigilance.Application.DTO;

public class CreateReportResponseDto
{
    /// <summary>Short code to look the report up or to dictate over the phone.</summary>
    public string NotificationNumber { get; set; } = null!;
    public Guid Id { get; set; }
}
