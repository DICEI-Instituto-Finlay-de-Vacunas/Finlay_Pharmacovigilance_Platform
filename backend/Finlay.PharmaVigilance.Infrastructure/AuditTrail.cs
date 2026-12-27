using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Infrastructure;

public class AuditTrail(FinlayDbContext context, IUserContextService currentUser) : IAuditTrail
{
    private static readonly TimeSpan SameVisit = TimeSpan.FromMinutes(10);

    public async Task ViewedAsync(params Guid[] reportIds)
    {
        var userId = currentUser.GetUserId();
        var since = CubaTime.Now - SameVisit;
        var recent = await context.AuditLogs
            .Where(a => a.AefiReportId != null && reportIds.Contains(a.AefiReportId.Value)
                && a.UserId == userId && a.Action == AuditActions.Viewed && a.CreatedAt > since)
            .Select(a => a.AefiReportId!.Value)
            .ToListAsync();

        foreach (var id in reportIds.Except(recent))
            context.AuditLogs.Add(Row(AuditActions.Viewed, nameof(AefiReport), id, id));
        await context.SaveChangesAsync();
    }

    public void Account(string action, User user, string? details = null)
    {
        var row = Row(action, nameof(User), user.Id, null);
        // Nobody is signed in yet when signing in or recovering the account.
        row.UserId ??= user.Id;
        row.UserName ??= user.UserName;
        row.IpAddress ??= currentUser.IPAddress;
        row.Details = details;
        context.AuditLogs.Add(row);
    }

    private AuditLog Row(string action, string entity, Guid entityId, Guid? reportId)
    {
        var userId = currentUser.GetUserIdOrNull();
        return new AuditLog
        {
            UserId = userId,
            UserName = currentUser.UserName,
            IpAddress = userId is null ? null : currentUser.IPAddress,
            Action = action,
            EntityName = entity,
            EntityId = entityId,
            AefiReportId = reportId
        };
    }
}
