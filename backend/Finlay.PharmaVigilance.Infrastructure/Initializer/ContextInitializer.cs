using Finlay.PharmaVigilance.Infrastructure.Encryption;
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

        var changed = await ProtectedData.ApplyAsync(context, encrypt: true);
        if (changed > 0)
            logger.LogInformation("{Count} values that were stored before are now encrypted", changed);
        await LockTrailAsync(context, logger);
    }

    /// <summary>Step back before an older version: see docs/infraestructura/publicar-y-volver-atras.md</summary>
    public static async Task DecryptAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FinlayDbContext>();
        if (await CountLocksAsync(context) > 0)
            foreach (var name in TrailLocks)
                await context.Database.ExecuteSqlRawAsync($"DROP TRIGGER IF EXISTS `{name}`");
        Console.WriteLine($"Descifrados {await ProtectedData.ApplyAsync(context, encrypt: false)} datos. No arranque esta versión: volvería a cifrarlos.");
    }

    private static readonly string[] TrailLocks = ["AuditLogs_no_update", "AuditLogs_no_delete"];

    /// <summary>
    /// The database itself refuses to change or delete the trail, even if a mistake in the code asked
    /// for it. TiDB has no triggers; there, only the code prevents it.
    /// </summary>
    private static async Task LockTrailAsync(FinlayDbContext context, ILogger logger)
    {
        if (await CountLocksAsync(context) == TrailLocks.Length)
            return;
        try
        {
            foreach (var name in TrailLocks)
            {
                await context.Database.ExecuteSqlRawAsync($"DROP TRIGGER IF EXISTS `{name}`");
                await context.Database.ExecuteSqlRawAsync($"CREATE TRIGGER `{name}` BEFORE {(name.EndsWith("update") ? "UPDATE" : "DELETE")} ON `AuditLogs` "
                    + "FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The trail cannot be changed'");
            }
        }
        catch (MySqlConnector.MySqlException ex)
        {
            logger.LogWarning("The database does not allow locking the trail (MySQL {Number}); only the application protects it", ex.Number);
        }
    }

    private static Task<int> CountLocksAsync(FinlayDbContext context) => context.Database.SqlQueryRaw<int>(
        "SELECT COUNT(*) AS `Value` FROM information_schema.triggers WHERE trigger_schema = DATABASE() AND event_object_table = 'AuditLogs'").SingleAsync();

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
