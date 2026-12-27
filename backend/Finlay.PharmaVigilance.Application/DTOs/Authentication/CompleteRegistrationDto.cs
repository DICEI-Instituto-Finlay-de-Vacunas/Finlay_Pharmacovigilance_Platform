using System.ComponentModel.DataAnnotations;

namespace Finlay.PharmaVigilance.Application.DTO;

public class CompleteRegistrationDto
{
    [Required(ErrorMessage = "El enlace no está completo."), StringLength(256)]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "El enlace no está completo."), StringLength(200)]
    public string Token { get; set; } = null!;

    [Required(ErrorMessage = "Falta la contraseña."), StringLength(128, ErrorMessage = "La contraseña es demasiado larga.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Falta el registro profesional."), StringLength(20, ErrorMessage = "Revise el registro profesional.")]
    public string ProfessionalNumber { get; set; } = null!;
}
