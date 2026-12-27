using System.Net;
using System.Text.Json;
using Finlay.PharmaVigilance.Application.Authentication;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Finlay.PharmaVigilance.Infrastructure.Outbox;

/// <summary>Turns a stored notice into an email. The text never includes data of the patient.</summary>
public class NoticeSender(
    FinlayDbContext context, IEmailService email, IIdentityManager identity, IConfiguration configuration) : IActivationLinks
{
    private string FrontendUrl => (configuration["Frontend:BaseUrl"] ?? "http://localhost:5173").TrimEnd('/');

    public async Task SendAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        switch (message.Type)
        {
            case nameof(ReportReceivedEvent):
                var received = Read<ReportReceivedEvent>(message);
                await SendAsync(await HeadEmailAsync(received.SectionResponsibleId), $"Reporte nuevo {received.ReportNumber}",
                    $"Llegó el reporte {received.ReportNumber} a su municipio. Entre para asignarlo a un médico.",
                    "Ver los reportes", "/manage-reports", cancellationToken);
                break;

            case nameof(ReviewLateEvent):
                var late = Read<ReviewLateEvent>(message);
                await SendAsync(await HeadEmailAsync(late.SectionResponsibleId), $"Reporte atrasado {late.ReportNumber}",
                    $"El reporte {late.ReportNumber} lleva más tiempo del previsto sin cerrarse. Puede llamar al médico o asignarlo a otro.",
                    "Ver los atrasados", "/manage-reports?ver=atrasados", cancellationToken);
                break;

            case nameof(ReviewerAssignedEvent):
                var assigned = Read<ReviewerAssignedEvent>(message);
                var reviewer = await context.MedicalReviewers.Where(m => m.Id == assigned.MedicalReviewerId)
                    .Select(m => m.User.Email).FirstOrDefaultAsync(cancellationToken);
                await SendAsync(reviewer, $"Le asignaron el reporte {assigned.ReportNumber}",
                    $"Tiene un reporte nuevo para revisar: {assigned.ReportNumber}.",
                    "Ver mis reportes", "/assigned-reports", cancellationToken);
                break;

            case nameof(ReviewerRegisteredEvent):
                var registered = Read<ReviewerRegisteredEvent>(message);
                var user = await context.Users.FirstOrDefaultAsync(u => u.Id == registered.UserId, cancellationToken);
                if (user is null || user.EmailConfirmed)
                    break;
                await SendAsync(user.Email, "Active su cuenta de Farmacovigilancia",
                    $"Hola, {user.UserName}. Le crearon una cuenta de médico revisor. Para activarla necesita su registro profesional y elegir una contraseña. El enlace vale 24 horas.",
                    "Activar mi cuenta", (await CreateAsync(user))[FrontendUrl.Length..], cancellationToken);
                break;

            case nameof(RecoveryRequestedEvent):
                var forgetful = await context.Users.FindAsync([Read<RecoveryRequestedEvent>(message).UserId], cancellationToken);
                if (forgetful is null)
                    break;
                await SendAsync(forgetful.Email, "Ponga una contraseña nueva",
                    $"Hola, {forgetful.UserName}. Pidieron cambiar la contraseña de su cuenta de Farmacovigilancia. El enlace vale 24 horas y una sola vez. Si no fue usted, no haga nada: su contraseña sigue igual.",
                    "Poner otra contraseña", (await CreateRecoveryAsync(forgetful))[FrontendUrl.Length..], cancellationToken);
                break;

            case nameof(RecoveryLinkCreatedEvent):
                var link = Read<RecoveryLinkCreatedEvent>(message);
                var owner = await context.Users.FindAsync([link.UserId], cancellationToken);
                await SendAsync(owner?.Email, "Crearon un enlace para cambiar su contraseña",
                    $"{link.CreatedBy} creó un enlace para poner otra contraseña en su cuenta de Farmacovigilancia. Si usted no lo pidió, avise cuanto antes al administrador.",
                    "Entrar", "/login", cancellationToken);
                break;
        }
    }

    public async Task<string> CreateAsync(User user) =>
        $"{FrontendUrl}/activate-account?email={Uri.EscapeDataString(user.Email!)}"
        + $"&token={Uri.EscapeDataString(await identity.GeneratePasswordResetToken(user))}";

    public async Task<string> CreateRecoveryAsync(User user) =>
        $"{FrontendUrl}/nueva-clave?email={Uri.EscapeDataString(user.Email!)}"
        + $"&token={Uri.EscapeDataString(await identity.GeneratePasswordResetToken(user))}";

    private async Task SendAsync(string? to, string subject, string text, string button, string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(to))
            return;
        var html = $"""
            <div style="font-family:Arial,sans-serif;font-size:16px;color:#1f2937;max-width:560px">
              <p>{WebUtility.HtmlEncode(text)}</p>
              <p><a href="{FrontendUrl}{WebUtility.HtmlEncode(path)}"
                    style="background:#0b4a8f;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none">{button}</a></p>
              <p style="font-size:13px;color:#6b7280">Farmacovigilancia · Instituto Finlay de Vacunas</p>
            </div>
            """;
        await email.SendAsync(to, subject, html, cancellationToken);
    }

    private Task<string?> HeadEmailAsync(Guid id) =>
        context.SectionResponsibles.Where(s => s.Id == id).Select(s => s.User.Email).FirstOrDefaultAsync();

    private static T Read<T>(OutboxMessage message) => JsonSerializer.Deserialize<T>(message.Payload)!;
}
