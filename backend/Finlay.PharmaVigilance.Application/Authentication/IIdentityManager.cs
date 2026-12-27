using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Finlay.PharmaVigilance.Application.Authentication;

public interface IIdentityManager
{
    Task<User> CreateUserAsync(User user, string password);
    Task AddRoles(string userId, string role);

    /// <summary>
    /// Null if the email or the password are wrong or the account is waiting after too many attempts.
    /// The caller cannot tell one from another, and neither can whoever is guessing.
    /// </summary>
    Task<User?> CheckCredentialsAsync(string email, string password);

    Task<User?> FindByEmailAsync(string email);
    Task<string> GeneratePasswordResetToken(User user);

    /// <summary>Also ends the wait after too many attempts.</summary>
    Task<IdentityResult> ResetPassword(User user, string token, string password);
    Task UpdateUser(User user);
}
