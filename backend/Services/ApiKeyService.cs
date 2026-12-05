using System.Security.Cryptography;
using System.Text;
using CeresAiManager.Dtos;
using CeresAiManager.Errors;
using CeresAiManager.Models;
using CeresAiManager.Repositories;

namespace CeresAiManager.Services;

public interface IApiKeyService
{
    Task<List<ApiKeyResponse>> GetByUserAsync(int userId, bool? isActive);
    Task<ApiKeyResponse> GetByIdAsync(int id);
    Task<CreatedApiKeyResponse> CreateAsync(int userId, ApiKeyRequest request);
    Task UpdateAsync(int id, ApiKeyUpdateRequest request);
    Task DeleteAsync(int id);
}

public class ApiKeyService(IApiKeyRepository keys, IUserRepository users, TimeProvider clock) : IApiKeyService
{
    public const string KeyPrefix = "sk-ceres-";

    public async Task<List<ApiKeyResponse>> GetByUserAsync(int userId, bool? isActive)
    {
        await EnsureUserExistsAsync(userId);
        var result = await keys.GetByUserAsync(userId, isActive);
        return result.Select(ApiKeyResponse.From).ToList();
    }

    public async Task<ApiKeyResponse> GetByIdAsync(int id)
        => ApiKeyResponse.From(await GetEntityAsync(id));

    public async Task<CreatedApiKeyResponse> CreateAsync(int userId, ApiKeyRequest request)
    {
        await EnsureUserExistsAsync(userId);
        EnsureExpiryIsInFuture(request.ExpiresAt);

        // 32 bytes aleatorios => 64 caracteres hexadecimales
        var plainKey = KeyPrefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

        var created = await keys.AddAsync(new ApiKey
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Hint = $"{KeyPrefix}…{plainKey[^4..]}",
            Hash = ComputeHash(plainKey),
            IsActive = true,
            ExpiresAt = request.ExpiresAt
        });

        return CreatedApiKeyResponse.From(created, plainKey);
    }

    public async Task UpdateAsync(int id, ApiKeyUpdateRequest request)
    {
        var key = await GetEntityAsync(id);
        if (request.ExpiresAt != key.ExpiresAt)
            EnsureExpiryIsInFuture(request.ExpiresAt);

        key.Name = request.Name.Trim();
        key.IsActive = request.IsActive;
        key.ExpiresAt = request.ExpiresAt;
        await keys.UpdateAsync(key);
    }

    public async Task DeleteAsync(int id)
    {
        if (!await keys.DeleteAsync(id))
            throw new NotFoundException($"No existe la clave {id}.");
    }

    /// <summary>SHA-256 en hexadecimal: es lo único que se guarda de la clave.</summary>
    public static string ComputeHash(string plainKey)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(plainKey)));

    private async Task<ApiKey> GetEntityAsync(int id)
        => await keys.GetByIdAsync(id) ?? throw new NotFoundException($"No existe la clave {id}.");

    private async Task EnsureUserExistsAsync(int userId)
    {
        if (await users.GetByIdAsync(userId) is null)
            throw new NotFoundException($"No existe el usuario {userId}.");
    }

    private void EnsureExpiryIsInFuture(DateTime? expiresAt)
    {
        if (expiresAt is { } date && date.ToUniversalTime() <= clock.GetUtcNow().UtcDateTime)
            throw new BadRequestException("La fecha de expiración debe ser futura.");
    }
}
