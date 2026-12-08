using CeresAiManager.Dtos;
using CeresAiManager.Errors;
using CeresAiManager.Repositories;

namespace CeresAiManager.Services;

public interface IStatsService
{
    Task<List<UsageByModelResponse>> GetUsageByModelAsync(DateTime? from, DateTime? to);
    Task<List<TopUserResponse>> GetTopUsersAsync(int limit, DateTime? from, DateTime? to);
    Task<List<DailyUsageResponse>> GetDailyUsageAsync(int days);
}

public class StatsService(IStatsRepository stats, TimeProvider clock) : IStatsService
{
    public Task<List<UsageByModelResponse>> GetUsageByModelAsync(DateTime? from, DateTime? to)
    {
        EnsureValidRange(from, to);
        return stats.GetUsageByModelAsync(from, to);
    }

    public Task<List<TopUserResponse>> GetTopUsersAsync(int limit, DateTime? from, DateTime? to)
    {
        if (limit is < 1 or > 100)
            throw new BadRequestException("'limit' debe estar entre 1 y 100.");
        EnsureValidRange(from, to);
        return stats.GetTopUsersAsync(limit, from, to);
    }

    public Task<List<DailyUsageResponse>> GetDailyUsageAsync(int days)
    {
        if (days is < 1 or > 365)
            throw new BadRequestException("'days' debe estar entre 1 y 365.");
        var (startOfToday, _) = DailyWindow.Today(clock);
        return stats.GetDailyUsageAsync(startOfToday.AddDays(-(days - 1)));
    }

    private static void EnsureValidRange(DateTime? from, DateTime? to)
    {
        if (from is { } f && to is { } t && f >= t)
            throw new BadRequestException("'from' debe ser anterior a 'to'.");
    }
}
