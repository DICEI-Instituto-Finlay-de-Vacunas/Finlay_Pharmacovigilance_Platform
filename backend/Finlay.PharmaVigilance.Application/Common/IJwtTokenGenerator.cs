using Finlay.PharmaVigilance.Domain.Entities;

namespace Finlay.PharmaVigilance.Application.Common.Authentication;

public interface IJwtTokenGenerator
{
    /// <summary>Short-lived pass. It stops working at once when its session (family) ends.</summary>
    Task<string> GenerateToken(User user, Guid sessionId);
}
