using Finlay.PharmaVigilance.Application.Common;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;

namespace Finlay.PharmaVigilance.Infrastructure.Authentication;

/// <summary>What the general rules let through: the name of the person, the obvious ones and the published ones.</summary>
public class PasswordRules(IHostEnvironment environment) : IPasswordValidator<User>
{
    private static readonly string[] Obvious =
        ["password", "contrasen", "contraseñ", "finlay", "vacuna", "farmacovigilancia", "qwerty", "12345", "abcde", "cuba20"];

    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string? password)
    {
        var text = (password ?? "").ToLowerInvariant();
        var own = new[] { user.UserName, user.Email?.Split('@')[0] }
            .OfType<string>().Where(n => n.Length >= 4).Select(n => n.ToLowerInvariant());

        // An obvious word is fine as part of a long phrase, not as the password with a number behind.
        var tooObvious = own.Any(text.Contains) || Obvious.Any(w => text.Contains(w) && text.Length < w.Length + 8)
            || (!environment.IsDevelopment() && PublishedValues.Contains(password));
        return Task.FromResult(tooObvious
            ? IdentityResult.Failed(new IdentityError { Code = "PasswordTooObvious", Description = "Esa contraseña es fácil de adivinar. Pruebe con varias palabras que solo usted relacione." })
            : IdentityResult.Success);
    }
}

/// <summary>The staff reads these messages.</summary>
public class SpanishIdentityErrors : IdentityErrorDescriber
{
    private static IdentityError Error(string code, string text) => new() { Code = code, Description = text };

    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"La contraseña necesita {length} letras o más.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "A la contraseña le falta un número.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "A la contraseña le falta una letra mayúscula.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "A la contraseña le falta una letra minúscula.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "A la contraseña le falta un signo, por ejemplo: . , - !");
    public override IdentityError PasswordRequiresUniqueChars(int count) => Error(nameof(PasswordRequiresUniqueChars), "La contraseña repite demasiado las mismas letras.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), $"El correo '{email}' ya está registrado.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), $"El usuario '{userName}' ya existe.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "El usuario solo puede llevar letras sin tilde, números y los signos . - _ @ +");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Revise el correo: le falta algo.");
}
