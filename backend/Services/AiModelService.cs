using CeresAiManager.Dtos;
using CeresAiManager.Errors;
using CeresAiManager.Models;
using CeresAiManager.Repositories;

namespace CeresAiManager.Services;

public interface IAiModelService
{
    Task<List<AiModel>> GetAllAsync(AiModelFilter filter);
    Task<AiModel> GetByIdAsync(int id);
    Task<AiModel> AddAsync(AiModelRequest request);
    Task UpdateAsync(int id, AiModelRequest request);
    Task DeleteAsync(int id);
}

public class AiModelService(IAiModelRepository models) : IAiModelService
{
    public Task<List<AiModel>> GetAllAsync(AiModelFilter filter) => models.GetAllAsync(filter);

    public async Task<AiModel> GetByIdAsync(int id)
        => await models.GetByIdAsync(id) ?? throw new NotFoundException($"No existe el modelo {id}.");

    public async Task<AiModel> AddAsync(AiModelRequest request)
    {
        if (await models.IdentifierExistsAsync(request.Identifier))
            throw new ConflictException($"Ya existe el modelo '{request.Identifier}'.");
        return await models.AddAsync(ToEntity(request));
    }

    public async Task UpdateAsync(int id, AiModelRequest request)
    {
        if (await models.IdentifierExistsAsync(request.Identifier, id))
            throw new ConflictException($"Ya existe el modelo '{request.Identifier}'.");

        var model = ToEntity(request);
        model.Id = id;
        if (!await models.UpdateAsync(model))
            throw new NotFoundException($"No existe el modelo {id}.");
    }

    public async Task DeleteAsync(int id)
    {
        // Borrarlo dejaría consumos sin modelo: en ese caso se desactiva.
        if (await models.HasUsageAsync(id))
            throw new ConflictException($"El modelo {id} tiene consumos registrados: desactívalo en lugar de borrarlo.");
        if (!await models.DeleteAsync(id))
            throw new NotFoundException($"No existe el modelo {id}.");
    }

    private static AiModel ToEntity(AiModelRequest request) => new()
    {
        Identifier = request.Identifier.Trim(),
        DisplayName = request.DisplayName.Trim(),
        Provider = request.Provider.Trim(),
        InputPricePerMillion = request.InputPricePerMillion,
        OutputPricePerMillion = request.OutputPricePerMillion,
        ContextWindow = request.ContextWindow,
        IsActive = request.IsActive
    };
}
