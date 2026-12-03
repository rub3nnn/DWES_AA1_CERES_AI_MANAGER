namespace CeresAiManager.Models;

public class AiModel
{
    public int Id { get; set; }

    /// <summary>Identificador que se envía al proveedor (ej. "claude-sonnet-5-5").</summary>
    public string Identifier { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public decimal InputPricePerMillion { get; set; }
    public decimal OutputPricePerMillion { get; set; }
    public int ContextWindow { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Coste en dólares de una petición con estos tokens.</summary>
    public decimal CalculateCost(int inputTokens, int outputTokens)
        => (inputTokens * InputPricePerMillion + outputTokens * OutputPricePerMillion) / 1_000_000m;
}
