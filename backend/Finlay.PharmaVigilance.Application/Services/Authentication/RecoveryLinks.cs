using Finlay.PharmaVigilance.Application.Common.EventBus;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Events;

namespace Finlay.PharmaVigilance.Application.Services.Authentication;

/// <summary>A recovery link that another person hands over: it leaves a trace and the owner is told.</summary>
public class RecoveryLinks(IActivationLinks links, IEventBus notices, IAuditTrail trail, IUserContextService currentUser, IUnitOfWork unitOfWork)
{
    public async Task<string> CreateAsync(User owner)
    {
        trail.Account(AuditActions.LinkCreated, owner);
        await notices.PublishAsync(new RecoveryLinkCreatedEvent { UserId = owner.Id, CreatedBy = currentUser.UserName ?? "La administración" });
        await unitOfWork.CompleteAsync();
        return await links.CreateRecoveryAsync(owner);
    }
}
