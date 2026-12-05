using CeresAiManager.Models;
using CeresAiManager.Repositories.Sql;
using Npgsql;

namespace CeresAiManager.Repositories;

public class ApiKeyRepository(NpgsqlDataSource db) : IApiKeyRepository
{
    private const string Columns = "id, user_id, name, hint, hash, is_active, created_at, expires_at, last_used_at";

    public async Task<List<ApiKey>> GetByUserAsync(int userId, bool? isActive)
    {
        await using var cmd = db.CreateCommand($@"
            SELECT {Columns} FROM api_keys
            WHERE user_id = @userId AND (@isActive::bool IS NULL OR is_active = @isActive)
            ORDER BY created_at DESC, id DESC");
        cmd.Parameters.AddWithValue("userId", userId);
        cmd.Parameters.AddWithValue("isActive", (object?)isActive ?? DBNull.Value);

        var keys = new List<ApiKey>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            keys.Add(Map(r));
        return keys;
    }

    public async Task<ApiKey?> GetByIdAsync(int id)
    {
        await using var cmd = db.CreateCommand($"SELECT {Columns} FROM api_keys WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<ApiKey?> GetByHashAsync(string hash)
    {
        await using var cmd = db.CreateCommand($"SELECT {Columns} FROM api_keys WHERE hash = @hash");
        cmd.Parameters.AddWithValue("hash", hash);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    public async Task<ApiKey> AddAsync(ApiKey key)
    {
        await using var cmd = db.CreateCommand($@"
            INSERT INTO api_keys (user_id, name, hint, hash, is_active, expires_at)
            VALUES (@userId, @name, @hint, @hash, @isActive, @expiresAt)
            RETURNING {Columns}");
        cmd.Parameters.AddWithValue("userId", key.UserId);
        cmd.Parameters.AddWithValue("name", key.Name);
        cmd.Parameters.AddWithValue("hint", key.Hint);
        cmd.Parameters.AddWithValue("hash", key.Hash);
        cmd.Parameters.AddWithValue("isActive", key.IsActive);
        cmd.Parameters.AddWithValue("expiresAt", (object?)key.ExpiresAt.AsUtc() ?? DBNull.Value);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return Map(r);
    }

    public async Task<bool> UpdateAsync(ApiKey key)
    {
        // El hash y la pista no se modifican nunca: una clave nueva es otra fila.
        await using var cmd = db.CreateCommand(@"
            UPDATE api_keys SET name = @name, is_active = @isActive, expires_at = @expiresAt
            WHERE id = @id");
        cmd.Parameters.AddWithValue("id", key.Id);
        cmd.Parameters.AddWithValue("name", key.Name);
        cmd.Parameters.AddWithValue("isActive", key.IsActive);
        cmd.Parameters.AddWithValue("expiresAt", (object?)key.ExpiresAt.AsUtc() ?? DBNull.Value);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var cmd = db.CreateCommand("DELETE FROM api_keys WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task MarkUsedAsync(int id, DateTime usedAtUtc)
    {
        await using var cmd = db.CreateCommand("UPDATE api_keys SET last_used_at = @usedAt WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("usedAt", usedAtUtc.AsUtc());
        await cmd.ExecuteNonQueryAsync();
    }

    private static ApiKey Map(NpgsqlDataReader r) => new()
    {
        Id = r.Get<int>("id"),
        UserId = r.Get<int>("user_id"),
        Name = r.Get<string>("name"),
        Hint = r.Get<string>("hint"),
        Hash = r.Get<string>("hash"),
        IsActive = r.Get<bool>("is_active"),
        CreatedAt = r.Get<DateTime>("created_at"),
        ExpiresAt = r.GetNullableDateTime("expires_at"),
        LastUsedAt = r.GetNullableDateTime("last_used_at")
    };
}
