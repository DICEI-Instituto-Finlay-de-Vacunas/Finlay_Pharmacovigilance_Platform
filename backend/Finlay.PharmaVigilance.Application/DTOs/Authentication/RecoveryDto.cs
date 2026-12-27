using System.ComponentModel.DataAnnotations;

namespace Finlay.PharmaVigilance.Application.DTO.Authentication;

public class RecoveryRequestDto
{
    [Required(ErrorMessage = "Falta el correo."), StringLength(256, ErrorMessage = "Revise el correo.")]
    public string Email { get; set; } = null!;

    /// <summary>Friendly Captcha solution.</summary>
    [StringLength(20_000)]
    public string? CaptchaToken { get; set; }
}

public class ResetPasswordDto
{
    [Required(ErrorMessage = "El enlace no está completo."), StringLength(256)]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "El enlace no está completo."), StringLength(200)]
    public string Token { get; set; } = null!;

    [Required(ErrorMessage = "Falta la contraseña."), StringLength(128, ErrorMessage = "La contraseña es demasiado larga.")]
    public string Password { get; set; } = null!;
}
