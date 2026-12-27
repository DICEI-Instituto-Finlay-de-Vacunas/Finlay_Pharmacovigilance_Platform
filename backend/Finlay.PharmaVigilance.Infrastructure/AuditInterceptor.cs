using System.Text.Encodings.Web;
using System.Text.Json;
using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Finlay.PharmaVigilance.Infrastructure;

/// <summary>
/// Dates every row and records who changed what, in the same operation as the change. The trail
/// itself can only grow: changing or deleting a row of it stops the whole operation.
/// </summary>
public class AuditInterceptor(IUserContextService currentUser) : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Record(eventData.Context!);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Record(eventData.Context!);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Record(DbContext context)
    {
        var now = CubaTime.Now;
        var userId = currentUser.GetUserIdOrNull();
        var trail = new List<AuditLog>();

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            if (entry.Entity is AuditLog && entry.State != EntityState.Added)
                throw new InvalidOperationException("El rastro no se puede cambiar ni borrar.");

            if (entry.Entity is User user && entry.State != EntityState.Deleted)
                (user.CreatedAt, user.UpdatedAt) = (entry.State == EntityState.Added ? now : user.CreatedAt, now);

            if (entry.Entity is not BasicEntity entity)
                continue;

            if (entry.State == EntityState.Added)
                entity.CreatedAt = now;
            if (entry.State != EntityState.Deleted)
                entity.UpdatedAt = now;

            // Notices and session keys are not data of a report; signing in and out is recorded apart.
            if (entity is AuditLog or OutboxMessage or RefreshToken)
                continue;

            var changed = entry.State == EntityState.Modified
                ? entry.Properties.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue)
                    && p.Metadata.Name != nameof(BasicEntity.UpdatedAt)).ToList()
                : [];
            if (entry.State == EntityState.Modified && changed.Count == 0)
                continue;

            trail.Add(new AuditLog
            {
                UserId = userId,
                UserName = currentUser.UserName,
                IpAddress = userId is null ? null : currentUser.IPAddress,
                Action = entry.State.ToString(),
                EntityName = entity.GetType().Name,
                EntityId = entry.Metadata.FindPrimaryKey()?.Properties is [{ ClrType: var type } key] && type == typeof(Guid)
                    ? (Guid?)entry.Property(key.Name).CurrentValue : null,
                AefiReportId = ReportOf(context, entity),
                Details = changed.Count == 0 ? null : string.Join(", ", changed.Select(p => p.Metadata.Name)),
                // What was added is in its own row; what was there before a change is only here.
                OldValues = entry.State switch
                {
                    EntityState.Modified => Values(changed, p => p.OriginalValue),
                    EntityState.Deleted => Values(entry.Properties, p => p.OriginalValue),
                    _ => null
                },
                NewValues = entry.State == EntityState.Modified ? Values(changed, p => p.CurrentValue) : null,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        if (trail.Count > 0)
            context.Set<AuditLog>().AddRange(trail);
    }

    private static string Values(IEnumerable<PropertyEntry> properties, Func<PropertyEntry, object?> value) =>
        JsonSerializer.Serialize(properties.ToDictionary(p => p.Metadata.Name, value), Json);

    private static Guid? ReportOf(DbContext context, BasicEntity entity) => entity switch
    {
        AefiReport report => context.Entry(report).Property(r => r.Id).CurrentValue,
        Vaccination vaccination => vaccination.AefiReportId,
        AdverseEvent adverseEvent => adverseEvent.AefiReportId,
        Alert alert => alert.AefiReportId,
        MedicalReviewAssignment assignment => assignment.AefiReportId,
        DataContribution contribution => contribution.AefiReportId,
        ReportDuplicate duplicate => duplicate.AefiReportCopyId,
        MedicalReview review => context.ChangeTracker.Entries<MedicalReviewAssignment>()
            .FirstOrDefault(a => a.Entity.Id == review.MedicalReviewAssignmentId || a.Entity == review.MedicalReviewAssignment)?.Entity.AefiReportId,
        VaccinatedSubject or Reporter => context.ChangeTracker.Entries<AefiReport>()
            .FirstOrDefault(r => r.Entity.VaccinatedSubject == entity || r.Entity.Reporter == entity)?.Entity.Id,
        _ => null
    };
}
