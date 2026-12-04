using CeresAiManager.Dtos;
using CeresAiManager.Models;

namespace CeresAiManager.Repositories;

public interface IPlanRepository
{
    Task<List<Plan>> GetAllAsync(PlanFilter filter);
    Task<Plan?> GetByIdAsync(int id);
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
    Task<bool> HasUsersAsync(int id);
    Task<Plan> AddAsync(Plan plan);
    Task<bool> UpdateAsync(Plan plan);
    Task<bool> DeleteAsync(int id);
}
