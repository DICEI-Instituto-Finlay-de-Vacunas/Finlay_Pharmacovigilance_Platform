using Finlay.PharmaVigilance.Domain.Entities;

namespace Finlay.PharmaVigilance.Application.IServices;

public interface IActivationLinks
{
    Task<string> CreateAsync(User user);
}
