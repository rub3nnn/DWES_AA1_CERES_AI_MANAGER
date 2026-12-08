using CeresAiManager.Dtos;
using CeresAiManager.Errors;
using CeresAiManager.Models;
using CeresAiManager.Repositories;

namespace CeresAiManager.Services;

public interface IUserService
{
    Task<List<User>> GetAllAsync(UserFilter filter);
    Task<List<User>> GetByPlanAsync(int planId, UserFilter filter);
    Task<User> GetByIdAsync(int id);
    Task<User> AddAsync(UserRequest request);
    Task UpdateAsync(int id, UserRequest request);
    Task DeleteAsync(int id);
}

public class UserService(IUserRepository users, IPlanRepository plans) : IUserService
{
    public Task<List<User>> GetAllAsync(UserFilter filter) => users.GetAllAsync(filter);

    public async Task<List<User>> GetByPlanAsync(int planId, UserFilter filter)
    {
        if (await plans.GetByIdAsync(planId) is null)
            throw new NotFoundException($"No existe el plan {planId}.");

        filter.PlanId = planId;
        return await users.GetAllAsync(filter);
    }

    public async Task<User> GetByIdAsync(int id)
        => await users.GetByIdAsync(id) ?? throw new NotFoundException($"No existe el usuario {id}.");

    public async Task<User> AddAsync(UserRequest request)
    {
        await EnsurePlanIsAssignableAsync(request.PlanId);
        if (await users.EmailExistsAsync(request.Email))
            throw new ConflictException($"Ya existe un usuario con el email {request.Email}.");

        return await users.AddAsync(ToEntity(request));
    }

    public async Task UpdateAsync(int id, UserRequest request)
    {
        var current = await GetByIdAsync(id);
        if (current.PlanId != request.PlanId)
            await EnsurePlanIsAssignableAsync(request.PlanId);
        if (await users.EmailExistsAsync(request.Email, id))
            throw new ConflictException($"Ya existe un usuario con el email {request.Email}.");

        var user = ToEntity(request);
        user.Id = id;
        await users.UpdateAsync(user);
    }

    public async Task DeleteAsync(int id)
    {
        // Borra en cascada sus claves y consumos.
        if (!await users.DeleteAsync(id))
            throw new NotFoundException($"No existe el usuario {id}.");
    }

    /// <summary>Un usuario solo puede pasar a un plan que exista y esté activo.</summary>
    private async Task EnsurePlanIsAssignableAsync(int planId)
    {
        var plan = await plans.GetByIdAsync(planId)
            ?? throw new BadRequestException($"No existe el plan {planId}.");
        if (!plan.IsActive)
            throw new BadRequestException($"El plan '{plan.Name}' no está activo y no admite usuarios nuevos.");
    }

    private static User ToEntity(UserRequest request) => new()
    {
        Name = request.Name.Trim(),
        Email = request.Email.Trim(),
        IsActive = request.IsActive,
        PlanId = request.PlanId
    };
}
