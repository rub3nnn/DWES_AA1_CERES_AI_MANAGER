using System.ComponentModel.DataAnnotations;

namespace CeresAiManager.Dtos;

public class AiModelRequest
{
    [Required(ErrorMessage = "El identificador es obligatorio.")]
    [StringLength(100, ErrorMessage = "El identificador no puede superar los 100 caracteres.")]
    [RegularExpression("^[a-z0-9][a-z0-9.-]*$", ErrorMessage = "El identificador solo admite minúsculas, números, puntos y guiones (ej. claude-sonnet-5-5).")]
    public string Identifier { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre visible es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre visible no puede superar los 100 caracteres.")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El proveedor es obligatorio.")]
    [StringLength(50, ErrorMessage = "El proveedor no puede superar los 50 caracteres.")]
    public string Provider { get; set; } = "Anthropic";

    [Range(typeof(decimal), "0", "10000", ErrorMessage = "El precio de entrada debe estar entre 0 y 10000.")]
    public decimal InputPricePerMillion { get; set; }

    [Range(typeof(decimal), "0", "10000", ErrorMessage = "El precio de salida debe estar entre 0 y 10000.")]
    public decimal OutputPricePerMillion { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La ventana de contexto debe ser mayor que cero.")]
    public int ContextWindow { get; set; }

    public bool IsActive { get; set; } = true;
}

public class AiModelFilter : ListFilter
{
    public string? Provider { get; set; }
    public bool? IsActive { get; set; }
    /// <summary>Precio máximo de salida por millón de tokens.</summary>
    public decimal? MaxOutputPrice { get; set; }
}
