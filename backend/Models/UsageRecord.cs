namespace CeresAiManager.Models;

/// <summary>Una petición atendida por la pasarela y los tokens que consumió.</summary>
public class UsageRecord
{
    public int Id { get; set; }
    public int ApiKeyId { get; set; }
    public int UserId { get; set; }
    public int AiModelId { get; set; }
    public string ModelIdentifier { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public decimal Cost { get; set; }
    public int DurationMs { get; set; }
    public DateTime CreatedAt { get; set; }

    public int TotalTokens => InputTokens + OutputTokens;
}
