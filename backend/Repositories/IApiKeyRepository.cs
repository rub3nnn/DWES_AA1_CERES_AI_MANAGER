using CeresAiManager.Models;

namespace CeresAiManager.Repositories;

public interface IApiKeyRepository
{
    Task<List<ApiKey>> GetByUserAsync(int userId, bool? isActive);
    Task<ApiKey?> GetByIdAsync(int id);
    Task<ApiKey?> GetByHashAsync(string hash);
    Task<ApiKey> AddAsync(ApiKey key);
    Task<bool> UpdateAsync(ApiKey key);
    Task<bool> DeleteAsync(int id);
    Task MarkUsedAsync(int id, DateTime usedAtUtc);
}
