using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Finlay.PharmaVigilance.Infrastructure.Encryption;

/// <summary>Reads and writes a column encrypted. Values from before are read as they are.</summary>
public sealed class ProtectedText(EncryptionService crypto)
    : ValueConverter<string, string>(value => crypto.Encrypt(value), stored => crypto.Decrypt(stored));

/// <summary>The model holds the key in its converters: another key means another model.</summary>
public sealed class ModelPerKey : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) => (context.GetType(), (context as FinlayDbContext)?.Crypto.KeyId, designTime);
}

/// <summary>
/// Moves the data that was already stored to its encrypted form when the server starts, and back
/// with "descifrar-datos". It can be interrupted and repeated: each value is changed on its own.
/// </summary>
public static class ProtectedData
{
    private const int Batch = 500;

    public static PropertyBuilder<string?> Protect(this PropertyBuilder<string?> property, EncryptionService crypto, string type = "text") =>
        property.HasConversion(new ProtectedText(crypto)!).HasColumnType(type);

    /// <returns>How many values were changed.</returns>
    public static async Task<int> ApplyAsync(FinlayDbContext context, bool encrypt, CancellationToken cancellationToken = default)
    {
        var crypto = context.Crypto;
        var total = 0;

        foreach (var (table, column) in Columns(context))
            total += await RewriteAsync(context, table, column, encrypt,
                encrypt ? crypto.Encrypt : crypto.Decrypt, cancellationToken);

        // This one was already encrypted, with the format of before.
        total += await RewriteAsync(context, "Reporters", nameof(Reporter.IdentityNumberEncrypted), encrypt,
            value => encrypt ? crypto.Encrypt(crypto.DecryptOld(value)) : crypto.EncryptOld(crypto.Decrypt(value)), cancellationToken);

        if (!encrypt)
        {
            // They are filled in again on the next start, perhaps with another key.
            await context.VaccinatedSubjects.ExecuteUpdateAsync(s => s.SetProperty(x => x.IdentityNumberIndex, (string?)null), cancellationToken);
            await context.MedicalReviewers.ExecuteUpdateAsync(s => s.SetProperty(x => x.IdentityNumberIndex, (string?)null), cancellationToken);
        }
        else
        {
            // Saving fills in the index (see FinlayDbContext).
            foreach (var subject in await context.VaccinatedSubjects.Where(s => s.IdentityNumberIndex == null && s.IdentityNumber != null).ToListAsync(cancellationToken))
                subject.IdentityNumberIndex = crypto.CreateBlindIndex(subject.IdentityNumber!.Value);
            foreach (var reviewer in await context.MedicalReviewers.Where(r => r.IdentityNumberIndex == null).ToListAsync(cancellationToken))
                reviewer.IdentityNumberIndex = crypto.CreateBlindIndex(reviewer.IdentityNumber.Value);
            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();
        }

        return total;
    }

    private static IEnumerable<(string Table, string Column)> Columns(FinlayDbContext context) =>
        from entity in context.Model.GetEntityTypes()
        let table = StoreObjectIdentifier.Create(entity, StoreObjectType.Table)
        where table is not null
        from property in entity.GetProperties()
        where property.GetValueConverter() is ProtectedText
        select (table.Value.Name, property.GetColumnName(table.Value)!);

    private static async Task<int> RewriteAsync(
        FinlayDbContext context, string table, string column, bool encrypt, Func<string, string> change, CancellationToken cancellationToken)
    {
        // Table and column come from the model, never from outside.
        var pending = encrypt ? $"NOT LIKE '{EncryptionService.Mark}%'" : $"LIKE '{EncryptionService.Mark}%'";
#pragma warning disable EF1002
        for (var total = 0; ;)
        {
            var rows = await context.Database.SqlQueryRaw<Row>(
                $"SELECT `Id`, `{column}` AS `Value` FROM `{table}` WHERE `{column}` <> '' AND `{column}` {pending} LIMIT {Batch}")
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
                await context.Database.ExecuteSqlRawAsync(
                    $"UPDATE `{table}` SET `{column}` = {{0}} WHERE `Id` = {{1}} AND `{column}` = {{2}}", [change(row.Value), row.Id, row.Value], cancellationToken);
            total += rows.Count;
            if (rows.Count < Batch)
                return total;
        }
#pragma warning restore EF1002
    }

    private sealed record Row(Guid Id, string Value);
}
