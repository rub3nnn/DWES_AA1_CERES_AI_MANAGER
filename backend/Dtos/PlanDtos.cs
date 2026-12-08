using System.ComponentModel.DataAnnotations;

namespace CeresAiManager.Dtos;

public class PlanRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 50 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "El límite diario debe ser mayor que cero.")]
    public int DailyTokenLimit { get; set; }

    [Range(typeof(decimal), "0", "999999.99", ErrorMessage = "El precio mensual debe estar entre 0 y 999999.99.")]
    public decimal MonthlyPrice { get; set; }

    public bool IsActive { get; set; } = true;
}

public class PlanFilter : ListFilter
{
    /// <summary>Busca planes cuyo nombre contenga este texto.</summary>
    public string? Name { get; set; }
    public bool? IsActive { get; set; }
    /// <summary>Solo planes con un límite diario igual o superior.</summary>
    public int? MinDailyLimit { get; set; }
}
