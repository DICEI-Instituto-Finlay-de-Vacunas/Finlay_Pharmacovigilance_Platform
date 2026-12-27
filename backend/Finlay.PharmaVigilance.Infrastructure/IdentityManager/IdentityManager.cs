using Finlay.PharmaVigilance.Application.Authentication;
using Finlay.PharmaVigilance.Application.Common;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;

namespace Finlay.PharmaVigilance.Infrastructure;

public class IdentityManager(
    UserManager<User> users, IAuditTrail trail, FinlayDbContext context, IHostEnvironment environment) : IIdentityManager
{
    private static string? _nobody;

    public async Task<User> CreateUserAsync(User user, string password)
    {
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        return user;
    }

    public async Task AddRoles(string userId, string role)
    {
        var user = await users.FindByIdAsync(userId) ?? throw new InvalidOperationException("Esa cuenta no existe.");
        var result = await users.AddToRoleAsync(user, role);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    public async Task<User?> CheckCredentialsAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || await users.IsLockedOutAsync(user))
        {
            // It takes as long as a real check, so the time does not tell which accounts exist.
            _nobody ??= users.PasswordHasher.HashPassword(new User(), Guid.NewGuid().ToString());
            users.PasswordHasher.VerifyHashedPassword(new User(), _nobody, password);
            return null;
        }

        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            trail.Account(AuditActions.SignInFailed, user);
            await context.SaveChangesAsync();
            return null;
        }

        if (!environment.IsDevelopment() && PublishedValues.Contains(password))
            throw new InvalidOperationException("Esa contraseña ya no es segura. Pulse «Olvidé mi contraseña» para poner otra.");

        await users.ResetAccessFailedCountAsync(user);
        return user;
    }

    public Task<User?> FindByEmailAsync(string email) => users.FindByEmailAsync(email);

    public Task<string> GeneratePasswordResetToken(User user) => users.GeneratePasswordResetTokenAsync(user);

    public async Task<IdentityResult> ResetPassword(User user, string token, string password)
    {
        var result = await users.ResetPasswordAsync(user, token, password);
        if (result.Succeeded)
        {
            await users.SetLockoutEndDateAsync(user, null);
            await users.ResetAccessFailedCountAsync(user);
        }
        return result;
    }

    public Task UpdateUser(User user) => users.UpdateAsync(user);
}
