using CeresAiManager.Dtos;
using CeresAiManager.Errors;
using CeresAiManager.Models;
using CeresAiManager.Repositories;

namespace CeresAiManager.Services;

public interface IPlanService
{
    Task<List<Plan>> GetAllAsync(PlanFilter filter);
    Task<Plan> GetByIdAsync(int id);
    Task<Plan> AddAsync(PlanRequest request);
    Task UpdateAsync(int id, PlanRequest request);
    Task DeleteAsync(int id);
}

public class PlanService(IPlanRepository plans) : IPlanService
{
    public Task<List<Plan>> GetAllAsync(PlanFilter filter) => plans.GetAllAsync(filter);

    public async Task<Plan> GetByIdAsync(int id)
        => await plans.GetByIdAsync(id) ?? throw new NotFoundException($"No existe el plan {id}.");

    public async Task<Plan> AddAsync(PlanRequest request)
    {
        if (await plans.NameExistsAsync(request.Name))
            throw new ConflictException($"Ya existe un plan llamado '{request.Name}'.");
        return await plans.AddAsync(ToEntity(request));
    }

    public async Task UpdateAsync(int id, PlanRequest request)
    {
        if (await plans.NameExistsAsync(request.Name, id))
            throw new ConflictException($"Ya existe un plan llamado '{request.Name}'.");

        var plan = ToEntity(request);
        plan.Id = id;
        if (!await plans.UpdateAsync(plan))
            throw new NotFoundException($"No existe el plan {id}.");
    }

    public async Task DeleteAsync(int id)
    {
        if (await plans.HasUsersAsync(id))
            throw new ConflictException($"El plan {id} tiene usuarios: cámbialos de plan o desactiva el plan.");
        if (!await plans.DeleteAsync(id))
            throw new NotFoundException($"No existe el plan {id}.");
    }

    private static Plan ToEntity(PlanRequest request) => new()
    {
        Name = request.Name.Trim(),
        DailyTokenLimit = request.DailyTokenLimit,
        MonthlyPrice = request.MonthlyPrice,
        IsActive = request.IsActive
    };
}
