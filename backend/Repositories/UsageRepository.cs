using CeresAiManager.Dtos;
using CeresAiManager.Models;
using CeresAiManager.Repositories.Sql;
using Npgsql;

namespace CeresAiManager.Repositories;

public class UsageRepository(NpgsqlDataSource db) : IUsageRepository
{
    private const string Select = @"
        SELECT ur.id, ur.api_key_id, k.user_id, ur.ai_model_id, m.identifier AS model_identifier,
               ur.input_tokens, ur.output_tokens, ur.cost, ur.duration_ms, ur.created_at
        FROM usage_records ur
        JOIN api_keys k  ON k.id = ur.api_key_id
        JOIN ai_models m ON m.id = ur.ai_model_id";

    private static readonly Dictionary<string, string> SortFields = Sorting.Fields(
        ("createdAt", "ur.created_at"),
        ("cost", "ur.cost"),
        ("tokens", "(ur.input_tokens + ur.output_tokens)"),
        ("duration", "ur.duration_ms"));

    public async Task<List<UsageRecord>> GetAsync(UsageFilter filter, int? userId = null)
    {
        var where = new SqlFilter()
            .Where("k.user_id = @userId", "userId", userId)
            .Where("ur.ai_model_id = @modelId", "modelId", filter.AiModelId)
            .Where("ur.api_key_id = @keyId", "keyId", filter.ApiKeyId)
            .Where("ur.created_at >= @from", "from", filter.From?.AsUtc())
            .Where("ur.created_at < @to", "to", filter.To?.AsUtc());

        // Por defecto, los más recientes primero.
        filter.Order ??= string.IsNullOrWhiteSpace(filter.SortBy) ? "desc" : null;
        var orderBy = Sorting.Resolve(filter, SortFields, "createdAt");

        await using var cmd = db.CreateCommand($"{Select}{where.Clause}{orderBy}, ur.id DESC");
        where.ApplyTo(cmd);

        var records = new List<UsageRecord>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            records.Add(Map(r));
        return records;
    }

    public async Task<UsageRecord?> GetByIdAsync(int id)
    {
        await using var cmd = db.CreateCommand($"{Select} WHERE ur.id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<UsageRecord> AddAsync(UsageRecord record)
    {
        await using var cmd = db.CreateCommand(@"
            INSERT INTO usage_records (api_key_id, ai_model_id, input_tokens, output_tokens, cost, duration_ms)
            VALUES (@keyId, @modelId, @input, @output, @cost, @duration)
            RETURNING id");
        cmd.Parameters.AddWithValue("keyId", record.ApiKeyId);
        cmd.Parameters.AddWithValue("modelId", record.AiModelId);
        cmd.Parameters.AddWithValue("input", record.InputTokens);
        cmd.Parameters.AddWithValue("output", record.OutputTokens);
        cmd.Parameters.AddWithValue("cost", record.Cost);
        cmd.Parameters.AddWithValue("duration", record.DurationMs);
        var id = (int)(await cmd.ExecuteScalarAsync())!;
        return (await GetByIdAsync(id))!;
    }

    public async Task<(long Tokens, int Requests, decimal Cost)> GetTotalsSinceAsync(int userId, DateTime sinceUtc)
    {
        await using var cmd = db.CreateCommand(@"
            SELECT COALESCE(SUM(ur.input_tokens + ur.output_tokens), 0)::bigint,
                   COUNT(*)::int,
                   COALESCE(SUM(ur.cost), 0)
            FROM usage_records ur
            JOIN api_keys k ON k.id = ur.api_key_id
            WHERE k.user_id = @userId AND ur.created_at >= @since");
        cmd.Parameters.AddWithValue("userId", userId);
        cmd.Parameters.AddWithValue("since", sinceUtc.AsUtc());
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetInt64(0), r.GetInt32(1), r.GetDecimal(2));
    }

    private static UsageRecord Map(NpgsqlDataReader r) => new()
    {
        Id = r.Get<int>("id"),
        ApiKeyId = r.Get<int>("api_key_id"),
        UserId = r.Get<int>("user_id"),
        AiModelId = r.Get<int>("ai_model_id"),
        ModelIdentifier = r.Get<string>("model_identifier"),
        InputTokens = r.Get<int>("input_tokens"),
        OutputTokens = r.Get<int>("output_tokens"),
        Cost = r.Get<decimal>("cost"),
        DurationMs = r.Get<int>("duration_ms"),
        CreatedAt = r.Get<DateTime>("created_at")
    };
}
