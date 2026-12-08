using CeresAiManager.Dtos;
using CeresAiManager.Models;

namespace CeresAiManager.Repositories;

public interface IAiModelRepository
{
    Task<List<AiModel>> GetAllAsync(AiModelFilter filter);
    Task<AiModel?> GetByIdAsync(int id);
    Task<AiModel?> GetByIdentifierAsync(string identifier);
    Task<bool> IdentifierExistsAsync(string identifier, int? excludeId = null);
    Task<bool> HasUsageAsync(int id);
    Task<AiModel> AddAsync(AiModel model);
    Task<bool> UpdateAsync(AiModel model);
    Task<bool> DeleteAsync(int id);
}
