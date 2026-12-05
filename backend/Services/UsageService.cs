using CeresAiManager.Dtos;
using CeresAiManager.Errors;
using CeresAiManager.Models;
using CeresAiManager.Repositories;

namespace CeresAiManager.Services;

public interface IUsageService
{
    Task<List<UsageRecord>> GetByUserAsync(int userId, UsageFilter filter);
    Task<List<UsageRecord>> GetByModelAsync(int modelId, UsageFilter filter);
    Task<TodayUsageResponse> GetTodayAsync(int userId);
}

public class UsageService(
    IUsageRepository usage,
    IUserRepository users,
    IPlanRepository plans,
    IAiModelRepository models,
    TimeProvider clock) : IUsageService
{
    public async Task<List<UsageRecord>> GetByUserAsync(int userId, UsageFilter filter)
    {
        if (await users.GetByIdAsync(userId) is null)
            throw new NotFoundException($"No existe el usuario {userId}.");
        EnsureValidRange(filter);
        return await usage.GetAsync(filter, userId);
    }

    public async Task<List<UsageRecord>> GetByModelAsync(int modelId, UsageFilter filter)
    {
        if (await models.GetByIdAsync(modelId) is null)
            throw new NotFoundException($"No existe el modelo {modelId}.");
        EnsureValidRange(filter);
        filter.AiModelId = modelId;
        return await usage.GetAsync(filter);
    }

    public async Task<TodayUsageResponse> GetTodayAsync(int userId)
    {
        var user = await users.GetByIdAsync(userId)
            ?? throw new NotFoundException($"No existe el usuario {userId}.");
        var plan = (await plans.GetByIdAsync(user.PlanId))!;

        var (startOfDay, resetsAt) = DailyWindow.Today(clock);
        var (tokens, requests, cost) = await usage.GetTotalsSinceAsync(userId, startOfDay);

        return new TodayUsageResponse
        {
            UserId = userId,
            Plan = plan.Name,
            DailyTokenLimit = plan.DailyTokenLimit,
            TokensUsedToday = tokens,
            TokensRemaining = Math.Max(0, plan.DailyTokenLimit - tokens),
            RequestsToday = requests,
            CostToday = cost,
            ResetsAtUtc = resetsAt
        };
    }

    private static void EnsureValidRange(UsageFilter filter)
    {
        if (filter.From is { } from && filter.To is { } to && from >= to)
            throw new BadRequestException("'from' debe ser anterior a 'to'.");
    }
}

/// <summary>El límite diario se reinicia a las 00:00 UTC.</summary>
public static class DailyWindow
{
    public static (DateTime Start, DateTime ResetsAt) Today(TimeProvider clock)
    {
        var today = clock.GetUtcNow().UtcDateTime.Date;
        return (DateTime.SpecifyKind(today, DateTimeKind.Utc), DateTime.SpecifyKind(today.AddDays(1), DateTimeKind.Utc));
    }
}
