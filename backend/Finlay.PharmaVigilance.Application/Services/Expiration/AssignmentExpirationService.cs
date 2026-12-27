using Finlay.PharmaVigilance.Application.Common.EventBus;
using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Finlay.PharmaVigilance.Domain.Events;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Application.Services;

/// <summary>
/// Tells the municipal head, once, that a review is late. The reviewer can still finish it; taking
/// the report away is the decision of the municipal head.
/// </summary>
public class AssignmentExpirationService(IUnitOfWork unitOfWork, IEventBus notices) : IAssignmentExpirationService
{
    public async Task ProcessExpiredAssignmentsAsync(CancellationToken cancellationToken = default)
    {
        var now = CubaTime.Now;
        var pending = await unitOfWork.GetRepository<MedicalReviewAssignment>()
            .GetAllByItems(a => a.Status == ReviewAssignmentStatus.Pending && a.ExpirationNotifiedAt == null)
            .Include(a => a.AefiReport).ThenInclude(r => r.AdverseEvents)
            .ToListAsync(cancellationToken);

        foreach (var assignment in pending)
        {
            var urgent = assignment.AefiReport.AdverseEvents.Any(e => e.GetPriority() == ReportPriority.High);
            if (now <= ReportRules.DueAt(assignment.AssignedAt, urgent))
                continue;

            assignment.ExpirationNotifiedAt = now;
            await notices.PublishAsync(new ReviewLateEvent
            {
                SectionResponsibleId = assignment.SectionResponsibleId,
                ReportNumber = assignment.AefiReport.NotificationNumber
            }, cancellationToken);
        }

        await unitOfWork.CompleteAsync(cancellationToken);
    }
}
