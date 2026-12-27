using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Finlay.PharmaVigilance.Infrastructure.BackgroundServices;

/// <summary>Once a day it deletes the keys of sessions that ended more than a month ago.</summary>
public class SessionCleanup(IServiceScopeFactory scopes, ILogger<SessionCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var limit = DateTime.UtcNow.AddDays(-30);
                await scope.ServiceProvider.GetRequiredService<FinlayDbContext>()
                    .RefreshTokens.Where(t => t.ExpiresAt < limit).ExecuteDeleteAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "The old sessions could not be deleted");
            }

            try { await Task.Delay(TimeSpan.FromDays(1), stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
