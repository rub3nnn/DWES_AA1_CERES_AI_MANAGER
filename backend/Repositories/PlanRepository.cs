using CeresAiManager.Dtos;
using CeresAiManager.Models;
using CeresAiManager.Repositories.Sql;
using Npgsql;

namespace CeresAiManager.Repositories;

public class PlanRepository(NpgsqlDataSource db) : IPlanRepository
{
    private const string Columns = "id, name, daily_token_limit, monthly_price, is_active, created_at";

    private static readonly Dictionary<string, string> SortFields = Sorting.Fields(
        ("name", "name"),
        ("dailyLimit", "daily_token_limit"),
        ("price", "monthly_price"),
        ("createdAt", "created_at"));

    public async Task<List<Plan>> GetAllAsync(PlanFilter filter)
    {
        var where = new SqlFilter()
            .Where("name ILIKE '%' || @name || '%'", "name", filter.Name)
            .Where("is_active = @isActive", "isActive", filter.IsActive)
            .Where("daily_token_limit >= @minLimit", "minLimit", filter.MinDailyLimit);
        var orderBy = Sorting.Resolve(filter, SortFields, "dailyLimit");

        await using var cmd = db.CreateCommand($"SELECT {Columns} FROM plans{where.Clause}{orderBy}, id");
        where.ApplyTo(cmd);

        var plans = new List<Plan>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            plans.Add(Map(r));
        return plans;
    }

    public async Task<Plan?> GetByIdAsync(int id)
    {
        await using var cmd = db.CreateCommand($"SELECT {Columns} FROM plans WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        await using var cmd = db.CreateCommand(
            "SELECT EXISTS(SELECT 1 FROM plans WHERE LOWER(name) = LOWER(@name) AND (@excludeId::int IS NULL OR id <> @excludeId))");
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("excludeId", (object?)excludeId ?? DBNull.Value);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<bool> HasUsersAsync(int id)
    {
        await using var cmd = db.CreateCommand("SELECT EXISTS(SELECT 1 FROM users WHERE plan_id = @id)");
        cmd.Parameters.AddWithValue("id", id);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<Plan> AddAsync(Plan plan)
    {
        await using var cmd = db.CreateCommand($@"
            INSERT INTO plans (name, daily_token_limit, monthly_price, is_active)
            VALUES (@name, @dailyLimit, @price, @isActive)
            RETURNING {Columns}");
        AddParameters(cmd, plan);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return Map(r);
    }

    public async Task<bool> UpdateAsync(Plan plan)
    {
        await using var cmd = db.CreateCommand(@"
            UPDATE plans SET name = @name, daily_token_limit = @dailyLimit,
                             monthly_price = @price, is_active = @isActive
            WHERE id = @id");
        AddParameters(cmd, plan);
        cmd.Parameters.AddWithValue("id", plan.Id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var cmd = db.CreateCommand("DELETE FROM plans WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static void AddParameters(NpgsqlCommand cmd, Plan p)
    {
        cmd.Parameters.AddWithValue("name", p.Name);
        cmd.Parameters.AddWithValue("dailyLimit", p.DailyTokenLimit);
        cmd.Parameters.AddWithValue("price", p.MonthlyPrice);
        cmd.Parameters.AddWithValue("isActive", p.IsActive);
    }

    private static Plan Map(NpgsqlDataReader r) => new()
    {
        Id = r.Get<int>("id"),
        Name = r.Get<string>("name"),
        DailyTokenLimit = r.Get<int>("daily_token_limit"),
        MonthlyPrice = r.Get<decimal>("monthly_price"),
        IsActive = r.Get<bool>("is_active"),
        CreatedAt = r.Get<DateTime>("created_at")
    };
}
