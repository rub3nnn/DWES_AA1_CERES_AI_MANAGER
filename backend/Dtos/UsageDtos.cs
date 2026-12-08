namespace CeresAiManager.Dtos;

public class UsageFilter : ListFilter
{
    public int? AiModelId { get; set; }
    public int? ApiKeyId { get; set; }
    /// <summary>Desde esta fecha (incluida), en UTC.</summary>
    public DateTime? From { get; set; }
    /// <summary>Hasta esta fecha (excluida), en UTC.</summary>
    public DateTime? To { get; set; }
}

/// <summary>Uso del día en curso frente al límite del plan.</summary>
public class TodayUsageResponse
{
    public int UserId { get; set; }
    public string Plan { get; set; } = string.Empty;
    public int DailyTokenLimit { get; set; }
    public long TokensUsedToday { get; set; }
    public long TokensRemaining { get; set; }
    public int RequestsToday { get; set; }
    public decimal CostToday { get; set; }
    public DateTime ResetsAtUtc { get; set; }
}
