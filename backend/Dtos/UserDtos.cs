using System.ComponentModel.DataAnnotations;

namespace CeresAiManager.Dtos;

public class UserRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    [StringLength(150, ErrorMessage = "El email no puede superar los 150 caracteres.")]
    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "El plan es obligatorio.")]
    public int PlanId { get; set; }
}

public class UserFilter : ListFilter
{
    /// <summary>Busca por nombre o email.</summary>
    public string? Search { get; set; }
    public int? PlanId { get; set; }
    public bool? IsActive { get; set; }
}
