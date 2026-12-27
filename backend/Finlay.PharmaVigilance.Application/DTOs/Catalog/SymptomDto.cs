using System.ComponentModel.DataAnnotations;

namespace Finlay.PharmaVigilance.Application.DTO;

public class SymptomDto
{
    [Required(ErrorMessage = "Symptom name is required.")]
    [StringLength(120, MinimumLength = 1, ErrorMessage = "El nombre del síntoma es demasiado largo (máximo 120 letras).")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category is required.")]
    [StringLength(30, MinimumLength = 1, ErrorMessage = "La categoría es demasiado larga (máximo 30 letras).")]
    public string Category { get; set; } = string.Empty;

    [Required(ErrorMessage = "IsActive status is required.")]
    public bool IsActive { get; set; }
    [StringLength(300, ErrorMessage = "La descripción es demasiado larga (máximo 300 letras).")]
    public string? Description { get; set; }
}