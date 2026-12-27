using System.Security.Cryptography;
using System.Text;
using Finlay.PharmaVigilance.Application.Authentication;
using Finlay.PharmaVigilance.Application.Common.Authentication;
using Finlay.PharmaVigilance.Application.Common.EventBus;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.DTO.Authentication;
using Finlay.PharmaVigilance.Application.IServices.Authentication;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Finlay.PharmaVigilance.Domain.Events;
using MapsterMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Application.Services.Authentication;

/// <summary>
/// Signing in, keeping the session open, activating and recovering an account. How long each thing
/// lasts and why: docs/seguridad/accesos.md
/// </summary>
public class IdentityService(
    IJwtTokenGenerator tokens,
    IMapper mapper,
    IIdentityManager accounts,
    IUnitOfWork unitOfWork,
    IEventBus notices,
    IAuditTrail trail) : IIdentityService
{
    public static readonly TimeSpan UnusedSession = TimeSpan.FromDays(7);
    public static readonly TimeSpan LongestSession = TimeSpan.FromDays(30);
    private static readonly TimeSpan LostAnswer = TimeSpan.FromMinutes(30);

    public async Task<UserResponseDTO> LoginUserAsync(LoginUserDto loginDto)
    {
        var user = await accounts.CheckCredentialsAsync(loginDto.Email, loginDto.Password)
            ?? throw new ArgumentException("El correo o la contraseña no son correctos. Después de varios intentos seguidos hay que esperar 15 minutos.");

        // A reviewer account can only be used after its owner activates it and sets a password.
        if (NeedsActivation(user))
            throw new InvalidOperationException("Todavía no ha activado su cuenta. Use el enlace que le enviaron o pídaselo a su jefe municipal.");

        var now = DateTime.UtcNow;
        var family = Guid.NewGuid();
        var (token, row) = NewToken(user.Id, family, now, now);
        await Sessions.CreateAsync(row);
        trail.Account(AuditActions.SignedIn, user);
        await unitOfWork.CompleteAsync();

        return new UserResponseDTO
        {
            Id = user.Id,
            UserName = user.UserName!,
            UserRole = user.UserRole,
            Token = await tokens.GenerateToken(user, family),
            RefreshToken = token
        };
    }

    public async Task<RefreshTokenResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var now = DateTime.UtcNow;
        var hash = Hash(refreshToken);
        var current = await Sessions.FirstOrDefaultAsync(t => t.Token == hash, default, t => t.User)
            ?? throw Over();

        RefreshToken? unused = null;
        if (current.Revoked)
        {
            // With a bad connection the answer with the new key may never have arrived, and two tabs
            // may ask at once. In both cases the replacement has not been used, so the session goes on.
            unused = current.ReplacedById is { } id ? await Sessions.FirstOrDefaultAsync(t => t.Id == id) : null;
            if (unused is null || unused.Revoked || now - (unused.ExpiresAt - UnusedSession) > LostAnswer)
            {
                // Somebody has a copy of an old key: the session ends for both.
                if (await EndAsync(t => t.FamilyId == current.FamilyId))
                    trail.Account(AuditActions.SessionStolen, current.User);
                await unitOfWork.CompleteAsync();
                throw Over();
            }
        }

        if (current.ExpiresAt < now || current.SessionStartedAt + LongestSession < now)
            throw Over();

        var (token, next) = NewToken(current.UserId, current.FamilyId, current.SessionStartedAt, now);
        await Sessions.CreateAsync(next);
        foreach (var old in new[] { current, unused }.OfType<RefreshToken>())
        {
            old.Revoked = true;
            old.ReplacedById = next.Id;
        }
        await unitOfWork.CompleteAsync();

        return new RefreshTokenResponseDto
        {
            AccessToken = await tokens.GenerateToken(current.User, current.FamilyId),
            RefreshToken = token
        };
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = Hash(refreshToken);
        if (await Sessions.FirstOrDefaultAsync(t => t.Token == hash, default, t => t.User) is not { } current)
            return;
        if (await EndAsync(t => t.FamilyId == current.FamilyId))
            trail.Account(AuditActions.SignedOut, current.User);
        await unitOfWork.CompleteAsync();
    }

    public async Task<string> RegisterAdminAsync(RegisterUserDto registerAdminDto)
    {
        var user = mapper.Map<User>(registerAdminDto);
        user.UserRole = UserRole.Admin.ToString();

        var created = await accounts.CreateUserAsync(user, registerAdminDto.Password);
        await accounts.AddRoles(created.Id.ToString(), UserRole.Admin.ToString());
        await unitOfWork.GetRepository<Admin>().CreateAsync(new Admin { UserId = created.Id, User = created });
        await unitOfWork.CompleteAsync();

        return "Administrator registered successfully.";
    }

    public async Task CompleteRegistrationAsync(CompleteRegistrationDto dto)
    {
        const string invalid = "El enlace no vale o ya se usó, o el registro profesional no es el que dio su jefe municipal. Pídale otro enlace.";

        var user = await accounts.FindByEmailAsync(dto.Email) ?? throw new InvalidOperationException(invalid);
        var reviewer = await unitOfWork.GetRepository<MedicalReviewer>().FirstOrDefaultAsync(mr => mr.UserId == user.Id);
        if (reviewer is null || reviewer.ProfessionalLicense != dto.ProfessionalNumber)
            throw new InvalidOperationException(invalid);

        await SetPasswordAsync(user, dto.Token, dto.Password, invalid);
        user.EmailConfirmed = true;
        await accounts.UpdateUser(user);
    }

    public async Task RequestRecoveryAsync(string email)
    {
        // Whoever asks gets the same answer whether the account exists or not.
        if (await accounts.FindByEmailAsync(email) is not { } user)
            return;
        if (NeedsActivation(user))
            await notices.PublishAsync(new ReviewerRegisteredEvent { UserId = user.Id });
        else
            await notices.PublishAsync(new RecoveryRequestedEvent { UserId = user.Id });
        await unitOfWork.CompleteAsync();
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        const string invalid = "El enlace no vale o ya se usó. Pida otro.";
        var user = await accounts.FindByEmailAsync(dto.Email);
        if (user is null || NeedsActivation(user))
            throw new InvalidOperationException(invalid);
        await SetPasswordAsync(user, dto.Token, dto.Password, invalid);
    }

    /// <summary>Whoever was inside with the old password is out.</summary>
    private async Task SetPasswordAsync(User user, string token, string password, string invalid)
    {
        var result = await accounts.ResetPassword(user, token, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? invalid : string.Join(" ", result.Errors.Select(e => e.Description)));

        await EndAsync(t => t.UserId == user.Id);
        trail.Account(AuditActions.PasswordChanged, user);
        await unitOfWork.CompleteAsync();
    }

    private static bool NeedsActivation(User user) =>
        user.UserRole == UserRole.MedicalReviewer.ToString() && !user.EmailConfirmed;

    // ---- Sessions ----

    private IRepository.IGenericRepository<RefreshToken> Sessions => unitOfWork.GetRepository<RefreshToken>();

    private static (string Token, RefreshToken Row) NewToken(Guid userId, Guid family, DateTime startedAt, DateTime now)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return (token, new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = Hash(token),
            FamilyId = family,
            SessionStartedAt = startedAt,
            ExpiresAt = now + UnusedSession,
            UserId = userId
        });
    }

    private async Task<bool> EndAsync(System.Linq.Expressions.Expression<Func<RefreshToken, bool>> which)
    {
        var open = await Sessions.GetAllByItems(which, t => !t.Revoked).ToListAsync();
        open.ForEach(t => t.Revoked = true);
        return open.Count > 0;
    }

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static UnauthorizedAccessException Over() => new("Su sesión terminó. Entre de nuevo.");
}
