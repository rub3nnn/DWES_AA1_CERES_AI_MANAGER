using CeresAiManager.Dtos;

namespace CeresAiManager.Repositories;

public interface IStatsRepository
{
    Task<List<UsageByModelResponse>> GetUsageByModelAsync(DateTime? fromUtc, DateTime? toUtc);
    Task<List<TopUserResponse>> GetTopUsersAsync(int limit, DateTime? fromUtc, DateTime? toUtc);
    Task<List<DailyUsageResponse>> GetDailyUsageAsync(DateTime fromUtc);
}
