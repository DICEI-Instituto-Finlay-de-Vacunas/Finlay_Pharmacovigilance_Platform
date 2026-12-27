using Finlay.PharmaVigilance.Domain.Entities;

namespace Finlay.PharmaVigilance.Application.IServices;

/// <summary>Links with which the owner of an account chooses the password. They work once and for 24 hours.</summary>
public interface IActivationLinks
{
    /// <summary>For a reviewer who has not activated the account yet.</summary>
    Task<string> CreateAsync(User user);

    /// <summary>For an account in use whose password was forgotten.</summary>
    Task<string> CreateRecoveryAsync(User user);
}
