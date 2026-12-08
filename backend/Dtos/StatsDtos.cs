namespace CeresAiManager.Dtos;

public class UsageByModelResponse
{
    public string Model { get; set; } = string.Empty;
    public int Requests { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public decimal TotalCost { get; set; }
    public decimal AverageCost { get; set; }
    public double AverageDurationMs { get; set; }
}

public class TopUserResponse
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Plan { get; set; } = string.Empty;
    public int Requests { get; set; }
    public long TotalTokens { get; set; }
    public decimal TotalCost { get; set; }
}

public class DailyUsageResponse
{
    public DateOnly Day { get; set; }
    public int Requests { get; set; }
    public long TotalTokens { get; set; }
    public decimal TotalCost { get; set; }
}
