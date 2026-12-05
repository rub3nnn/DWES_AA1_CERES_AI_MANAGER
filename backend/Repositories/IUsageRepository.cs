using CeresAiManager.Dtos;
using CeresAiManager.Models;

namespace CeresAiManager.Repositories;

public interface IUsageRepository
{
    /// <summary>Consumos filtrados; userId acota además por usuario.</summary>
    Task<List<UsageRecord>> GetAsync(UsageFilter filter, int? userId = null);
    Task<UsageRecord?> GetByIdAsync(int id);
    Task<UsageRecord> AddAsync(UsageRecord record);

    /// <summary>Tokens, peticiones y coste de un usuario desde una fecha (UTC).</summary>
    Task<(long Tokens, int Requests, decimal Cost)> GetTotalsSinceAsync(int userId, DateTime sinceUtc);
}
