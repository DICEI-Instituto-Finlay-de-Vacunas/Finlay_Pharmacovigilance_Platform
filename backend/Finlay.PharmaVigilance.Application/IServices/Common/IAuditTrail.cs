using Finlay.PharmaVigilance.Domain.Entities;

namespace Finlay.PharmaVigilance.Application.IServices.Common;

/// <summary>
/// What the platform cannot deduce from a change in the data: who opened a report and what happened
/// to an account. Changes are recorded on their own when saving (AuditInterceptor).
/// </summary>
public interface IAuditTrail
{
    /// <summary>Opening it again within a few minutes is the same visit.</summary>
    Task ViewedAsync(params Guid[] reportIds);

    /// <summary>It is stored when the caller saves.</summary>
    void Account(string action, User user, string? details = null);
}
