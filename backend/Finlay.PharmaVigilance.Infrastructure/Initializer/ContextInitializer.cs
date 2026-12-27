using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Finlay.PharmaVigilance.Infrastructure.Initializer;

/// <summary>Applies the pending migrations when the application starts.</summary>
public static class DatabaseInitializer
{
    private const int Attempts = 60;

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FinlayDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

        // After a power cut everything starts at once and the database needs a while to recover.
        for (var attempt = 1; attempt < Attempts && !await context.Database.CanConnectAsync() && await IsUnreachableAsync(context); attempt++)
        {
            logger.LogWarning("The database does not answer yet (attempt {Attempt})", attempt);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        await context.Database.MigrateAsync();
    }

    /// <summary>A server that answers "unknown database" is ready: the migration creates the database.</summary>
    private static async Task<bool> IsUnreachableAsync(FinlayDbContext context)
    {
        try
        {
            await context.Database.OpenConnectionAsync();
            await context.Database.CloseConnectionAsync();
            return false;
        }
        catch (MySqlConnector.MySqlException ex)
        {
            return ex.ErrorCode != MySqlConnector.MySqlErrorCode.UnknownDatabase;
        }
    }
}
