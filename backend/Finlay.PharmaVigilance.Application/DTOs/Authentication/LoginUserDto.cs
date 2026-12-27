

using System.ComponentModel.DataAnnotations;
using Finlay.PharmaVigilance.Application.Validators.Attribute;

namespace Finlay.PharmaVigilance.Application.DTO.Authentication;

public class LoginUserDto
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "The email is not in a valid format.")]
    [EmailValidation]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(128, ErrorMessage = "La contraseña es demasiado larga.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Friendly Captcha solution, verified by the login endpoint.</summary>
    [StringLength(20_000)]
    public string? Token { get; set; }

}