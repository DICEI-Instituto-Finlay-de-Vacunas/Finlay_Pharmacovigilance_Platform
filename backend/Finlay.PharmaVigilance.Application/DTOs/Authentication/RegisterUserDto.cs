using System.ComponentModel.DataAnnotations;
using Finlay.PharmaVigilance.Application.Validators.Attribute;

namespace Finlay.PharmaVigilance.Application.DTO.Authentication;

/// <summary>
/// Data shared by every account, without a password: reviewers choose theirs on activation.
/// </summary>
public class RegisterUserBaseDto
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "El usuario es demasiado largo.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "The email is not in a valid format.")]
    [EmailValidation]
    [StringLength(100, ErrorMessage = "El correo es demasiado largo.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Phone number of the Medical Reviewer.
    /// </summary>
    [Required(ErrorMessage = "Phone number is required")]
    [Phone(ErrorMessage = "Phone number is not in a valid format.")]
    [StringLength(20, ErrorMessage = "Revise el teléfono.")]
    public string PhoneNumber { get; set; } = string.Empty;
}

public class RegisterUserDto : RegisterUserBaseDto
{
    [Required(ErrorMessage = "Password is required")]
    [StringLength(128, MinimumLength = 10, ErrorMessage = "La contraseña necesita entre 10 y 128 letras.")]
    public string Password { get; set; } = string.Empty;
}
