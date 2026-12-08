using CeresAiManager.Dtos;
using CeresAiManager.Models;
using CeresAiManager.Repositories.Sql;
using Npgsql;

namespace CeresAiManager.Repositories;

public class UserRepository(NpgsqlDataSource db) : IUserRepository
{
    private const string Select = @"
        SELECT u.id, u.name, u.email, u.is_active, u.plan_id, p.name AS plan_name, u.created_at
        FROM users u
        JOIN plans p ON p.id = u.plan_id";

    private static readonly Dictionary<string, string> SortFields = Sorting.Fields(
        ("name", "u.name"),
        ("email", "u.email"),
        ("plan", "p.name"),
        ("createdAt", "u.created_at"));

    public async Task<List<User>> GetAllAsync(UserFilter filter)
    {
        var where = new SqlFilter()
            .Where("(u.name ILIKE '%' || @search || '%' OR u.email ILIKE '%' || @search || '%')", "search", filter.Search)
            .Where("u.plan_id = @planId", "planId", filter.PlanId)
            .Where("u.is_active = @isActive", "isActive", filter.IsActive);
        var orderBy = Sorting.Resolve(filter, SortFields, "name");

        await using var cmd = db.CreateCommand($"{Select}{where.Clause}{orderBy}, u.id");
        where.ApplyTo(cmd);

        var users = new List<User>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            users.Add(Map(r));
        return users;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        await using var cmd = db.CreateCommand($"{Select} WHERE u.id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        await using var cmd = db.CreateCommand(
            "SELECT EXISTS(SELECT 1 FROM users WHERE LOWER(email) = LOWER(@email) AND (@excludeId::int IS NULL OR id <> @excludeId))");
        cmd.Parameters.AddWithValue("email", email);
        cmd.Parameters.AddWithValue("excludeId", (object?)excludeId ?? DBNull.Value);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<User> AddAsync(User user)
    {
        await using var cmd = db.CreateCommand(@"
            INSERT INTO users (name, email, is_active, plan_id)
            VALUES (@name, @email, @isActive, @planId)
            RETURNING id");
        AddParameters(cmd, user);
        var id = (int)(await cmd.ExecuteScalarAsync())!;
        return (await GetByIdAsync(id))!;
    }

    public async Task<bool> UpdateAsync(User user)
    {
        await using var cmd = db.CreateCommand(@"
            UPDATE users SET name = @name, email = @email, is_active = @isActive, plan_id = @planId
            WHERE id = @id");
        AddParameters(cmd, user);
        cmd.Parameters.AddWithValue("id", user.Id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var cmd = db.CreateCommand("DELETE FROM users WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static void AddParameters(NpgsqlCommand cmd, User u)
    {
        cmd.Parameters.AddWithValue("name", u.Name);
        cmd.Parameters.AddWithValue("email", u.Email);
        cmd.Parameters.AddWithValue("isActive", u.IsActive);
        cmd.Parameters.AddWithValue("planId", u.PlanId);
    }

    private static User Map(NpgsqlDataReader r) => new()
    {
        Id = r.Get<int>("id"),
        Name = r.Get<string>("name"),
        Email = r.Get<string>("email"),
        IsActive = r.Get<bool>("is_active"),
        PlanId = r.Get<int>("plan_id"),
        PlanName = r.Get<string>("plan_name"),
        CreatedAt = r.Get<DateTime>("created_at")
    };
}
