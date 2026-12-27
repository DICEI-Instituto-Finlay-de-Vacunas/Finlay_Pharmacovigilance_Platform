namespace Finlay.PharmaVigilance.Application.IServices;

public interface IEmailService
{
    /// <summary>False when no mail server is configured: notices then stay inside the platform.</summary>
    bool IsConfigured { get; }

    /// <summary>Throws if it could not be handed over; the notice is then tried again later.</summary>
    Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default);
}
