using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Finlay.PharmaVigilance.Infrastructure.Outbox;

/// <summary>
/// Sends the stored notices, retrying with growing waits. A notice is only marked as sent after it
/// left, so a power cut can repeat an email but never lose one.
/// </summary>
public class OutboxWorker(IServiceScopeFactory scopes, ILogger<OutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await SendNextAsync(stoppingToken)) { }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "The pending notices could not be read");
            }

            try { await Task.Delay(Pause, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task<bool> SendNextAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        // Without a mail server the notices wait; the lists inside the platform show the same.
        if (!scope.ServiceProvider.GetRequiredService<IEmailService>().IsConfigured)
            return false;

        var context = scope.ServiceProvider.GetRequiredService<FinlayDbContext>();
        var now = DateTime.UtcNow;
        var message = await context.OutboxMessages
            .Where(m => m.ProcessedAtUtc == null && m.NextAttemptAtUtc <= now)
            .OrderBy(m => m.OccurredAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (message is null)
            return false;

        try
        {
            // A mail server configured months later must not send old news.
            if (now - message.OccurredAtUtc < TimeSpan.FromDays(30))
                await scope.ServiceProvider.GetRequiredService<NoticeSender>().SendAsync(message, cancellationToken);
            message.ProcessedAtUtc = DateTime.UtcNow;
            message.LastError = null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            message.Attempts++;
            var wait = TimeSpan.FromSeconds(Math.Min(30 * Math.Pow(2, message.Attempts - 1), 6 * 3600));
            message.NextAttemptAtUtc = DateTime.UtcNow + wait;
            message.LastError = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            logger.LogWarning("Notice {Type} not sent (attempt {Attempts}); next try in {Wait}", message.Type, message.Attempts, wait);
        }

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
