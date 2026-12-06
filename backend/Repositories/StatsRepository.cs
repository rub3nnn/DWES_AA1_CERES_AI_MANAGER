using CeresAiManager.Dtos;
using CeresAiManager.Repositories.Sql;
using Npgsql;

namespace CeresAiManager.Repositories;

public class StatsRepository(NpgsqlDataSource db) : IStatsRepository
{
    public async Task<List<UsageByModelResponse>> GetUsageByModelAsync(DateTime? fromUtc, DateTime? toUtc)
    {
        var where = DateRange(fromUtc, toUtc);
        await using var cmd = db.CreateCommand($@"
            SELECT m.identifier,
                   COUNT(*)::int                  AS requests,
                   SUM(ur.input_tokens)::bigint   AS input_tokens,
                   SUM(ur.output_tokens)::bigint  AS output_tokens,
                   SUM(ur.cost)                   AS total_cost,
                   AVG(ur.cost)                   AS average_cost,
                   AVG(ur.duration_ms)::float8    AS average_duration
            FROM usage_records ur
            JOIN ai_models m ON m.id = ur.ai_model_id
            {where.Clause}
            GROUP BY m.identifier
            ORDER BY total_cost DESC");
        where.ApplyTo(cmd);

        var result = new List<UsageByModelResponse>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            result.Add(new UsageByModelResponse
            {
                Model = r.GetString(0),
                Requests = r.GetInt32(1),
                InputTokens = r.GetInt64(2),
                OutputTokens = r.GetInt64(3),
                TotalCost = r.GetDecimal(4),
                AverageCost = Math.Round(r.GetDecimal(5), 6),
                AverageDurationMs = Math.Round(r.GetDouble(6), 1)
            });
        }
        return result;
    }

    public async Task<List<TopUserResponse>> GetTopUsersAsync(int limit, DateTime? fromUtc, DateTime? toUtc)
    {
        var where = DateRange(fromUtc, toUtc);
        await using var cmd = db.CreateCommand($@"
            SELECT u.id, u.name, p.name,
                   COUNT(*)::int                                      AS requests,
                   SUM(ur.input_tokens + ur.output_tokens)::bigint    AS tokens,
                   SUM(ur.cost)                                       AS cost
            FROM usage_records ur
            JOIN api_keys k ON k.id = ur.api_key_id
            JOIN users u    ON u.id = k.user_id
            JOIN plans p    ON p.id = u.plan_id
            {where.Clause}
            GROUP BY u.id, u.name, p.name
            ORDER BY tokens DESC
            LIMIT @limit");
        where.ApplyTo(cmd);
        cmd.Parameters.AddWithValue("limit", limit);

        var result = new List<TopUserResponse>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            result.Add(new TopUserResponse
            {
                UserId = r.GetInt32(0),
                Name = r.GetString(1),
                Plan = r.GetString(2),
                Requests = r.GetInt32(3),
                TotalTokens = r.GetInt64(4),
                TotalCost = r.GetDecimal(5)
            });
        }
        return result;
    }

    public async Task<List<DailyUsageResponse>> GetDailyUsageAsync(DateTime fromUtc)
    {
        await using var cmd = db.CreateCommand(@"
            SELECT (ur.created_at AT TIME ZONE 'UTC')::date           AS day,
                   COUNT(*)::int                                     AS requests,
                   SUM(ur.input_tokens + ur.output_tokens)::bigint   AS tokens,
                   SUM(ur.cost)                                      AS cost
            FROM usage_records ur
            WHERE ur.created_at >= @from
            GROUP BY day
            ORDER BY day");
        cmd.Parameters.AddWithValue("from", fromUtc.AsUtc());

        var result = new List<DailyUsageResponse>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            result.Add(new DailyUsageResponse
            {
                Day = r.GetFieldValue<DateOnly>(0),
                Requests = r.GetInt32(1),
                TotalTokens = r.GetInt64(2),
                TotalCost = r.GetDecimal(3)
            });
        }
        return result;
    }

    private static SqlFilter DateRange(DateTime? fromUtc, DateTime? toUtc) => new SqlFilter()
        .Where("ur.created_at >= @from", "from", fromUtc?.AsUtc())
        .Where("ur.created_at < @to", "to", toUtc?.AsUtc());
}
