using CeresAiManager.Dtos;
using CeresAiManager.Models;
using CeresAiManager.Repositories.Sql;
using Npgsql;

namespace CeresAiManager.Repositories;

public class AiModelRepository(NpgsqlDataSource db) : IAiModelRepository
{
    private const string Columns = @"id, identifier, display_name, provider, input_price_per_million,
        output_price_per_million, context_window, is_active, created_at";

    private static readonly Dictionary<string, string> SortFields = Sorting.Fields(
        ("identifier", "identifier"),
        ("provider", "provider"),
        ("inputPrice", "input_price_per_million"),
        ("outputPrice", "output_price_per_million"),
        ("createdAt", "created_at"));

    public async Task<List<AiModel>> GetAllAsync(AiModelFilter filter)
    {
        var where = new SqlFilter()
            .Where("LOWER(provider) = LOWER(@provider)", "provider", filter.Provider)
            .Where("is_active = @isActive", "isActive", filter.IsActive)
            .Where("output_price_per_million <= @maxOutputPrice", "maxOutputPrice", filter.MaxOutputPrice);
        var orderBy = Sorting.Resolve(filter, SortFields, "identifier");

        await using var cmd = db.CreateCommand($"SELECT {Columns} FROM ai_models{where.Clause}{orderBy}, id");
        where.ApplyTo(cmd);

        var models = new List<AiModel>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            models.Add(Map(r));
        return models;
    }

    public async Task<AiModel?> GetByIdAsync(int id)
    {
        await using var cmd = db.CreateCommand($"SELECT {Columns} FROM ai_models WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<AiModel?> GetByIdentifierAsync(string identifier)
    {
        await using var cmd = db.CreateCommand($"SELECT {Columns} FROM ai_models WHERE identifier = @identifier");
        cmd.Parameters.AddWithValue("identifier", identifier);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<bool> IdentifierExistsAsync(string identifier, int? excludeId = null)
    {
        await using var cmd = db.CreateCommand(
            "SELECT EXISTS(SELECT 1 FROM ai_models WHERE identifier = @identifier AND (@excludeId::int IS NULL OR id <> @excludeId))");
        cmd.Parameters.AddWithValue("identifier", identifier);
        cmd.Parameters.AddWithValue("excludeId", (object?)excludeId ?? DBNull.Value);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<bool> HasUsageAsync(int id)
    {
        await using var cmd = db.CreateCommand("SELECT EXISTS(SELECT 1 FROM usage_records WHERE ai_model_id = @id)");
        cmd.Parameters.AddWithValue("id", id);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<AiModel> AddAsync(AiModel model)
    {
        await using var cmd = db.CreateCommand($@"
            INSERT INTO ai_models (identifier, display_name, provider, input_price_per_million,
                                   output_price_per_million, context_window, is_active)
            VALUES (@identifier, @displayName, @provider, @inputPrice, @outputPrice, @contextWindow, @isActive)
            RETURNING {Columns}");
        AddParameters(cmd, model);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return Map(r);
    }

    public async Task<bool> UpdateAsync(AiModel model)
    {
        await using var cmd = db.CreateCommand(@"
            UPDATE ai_models SET identifier = @identifier, display_name = @displayName, provider = @provider,
                input_price_per_million = @inputPrice, output_price_per_million = @outputPrice,
                context_window = @contextWindow, is_active = @isActive
            WHERE id = @id");
        AddParameters(cmd, model);
        cmd.Parameters.AddWithValue("id", model.Id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var cmd = db.CreateCommand("DELETE FROM ai_models WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static void AddParameters(NpgsqlCommand cmd, AiModel m)
    {
        cmd.Parameters.AddWithValue("identifier", m.Identifier);
        cmd.Parameters.AddWithValue("displayName", m.DisplayName);
        cmd.Parameters.AddWithValue("provider", m.Provider);
        cmd.Parameters.AddWithValue("inputPrice", m.InputPricePerMillion);
        cmd.Parameters.AddWithValue("outputPrice", m.OutputPricePerMillion);
        cmd.Parameters.AddWithValue("contextWindow", m.ContextWindow);
        cmd.Parameters.AddWithValue("isActive", m.IsActive);
    }

    private static AiModel Map(NpgsqlDataReader r) => new()
    {
        Id = r.Get<int>("id"),
        Identifier = r.Get<string>("identifier"),
        DisplayName = r.Get<string>("display_name"),
        Provider = r.Get<string>("provider"),
        InputPricePerMillion = r.Get<decimal>("input_price_per_million"),
        OutputPricePerMillion = r.Get<decimal>("output_price_per_million"),
        ContextWindow = r.Get<int>("context_window"),
        IsActive = r.Get<bool>("is_active"),
        CreatedAt = r.Get<DateTime>("created_at")
    };
}
