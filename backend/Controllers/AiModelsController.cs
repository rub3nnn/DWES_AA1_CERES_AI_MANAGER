using CeresAiManager.Dtos;
using CeresAiManager.Models;
using CeresAiManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace CeresAiManager.Controllers;

[ApiController]
[Route("api/models")]
[Tags("Modelos de IA")]
[Produces("application/json")]
public class AiModelsController(IAiModelService models, IUsageService usage) : ControllerBase
{
    /// <summary>Listar modelos</summary>
    /// <remarks>Filtros: provider, isActive, maxOutputPrice. Ordenable por: identifier, provider, inputPrice, outputPrice, createdAt.</remarks>
    /// <response code="200">Modelos que cumplen los filtros.</response>
    /// <response code="400">Campo de ordenación no válido.</response>
    [HttpGet]
    [ProducesResponseType<List<AiModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<AiModel>>> GetAll([FromQuery] AiModelFilter filter)
        => Ok(await models.GetAllAsync(filter));

    /// <summary>Obtener un modelo</summary>
    /// <param name="id">Id del modelo.</param>
    /// <response code="200">El modelo.</response>
    /// <response code="404">No existe el modelo.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<AiModel>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AiModel>> GetById(int id)
        => Ok(await models.GetByIdAsync(id));

    /// <summary>Listar consumos de un modelo</summary>
    /// <remarks>Filtros: apiKeyId, from, to. Ordenable por: createdAt, cost, tokens, duration.</remarks>
    /// <param name="id">Id del modelo.</param>
    /// <param name="filter">Filtros del listado.</param>
    /// <response code="200">Consumos registrados con este modelo.</response>
    /// <response code="400">Filtros u ordenación no válidos.</response>
    /// <response code="404">No existe el modelo.</response>
    [HttpGet("{id:int}/usage")]
    [ProducesResponseType<List<UsageRecord>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UsageRecord>>> GetUsage(int id, [FromQuery] UsageFilter filter)
        => Ok(await usage.GetByModelAsync(id, filter));

    /// <summary>Crear un modelo</summary>
    /// <response code="201">Modelo creado.</response>
    /// <response code="400">Datos no válidos.</response>
    /// <response code="409">Ya existe un modelo con ese identificador.</response>
    [HttpPost]
    [ProducesResponseType<AiModel>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AiModel>> Create(AiModelRequest request)
    {
        var created = await models.AddAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Actualizar un modelo</summary>
    /// <param name="id">Id del modelo.</param>
    /// <param name="request">Nuevos datos del modelo.</param>
    /// <response code="204">Modelo actualizado.</response>
    /// <response code="400">Datos no válidos.</response>
    /// <response code="404">No existe el modelo.</response>
    /// <response code="409">Ya existe otro modelo con ese identificador.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, AiModelRequest request)
    {
        await models.UpdateAsync(id, request);
        return NoContent();
    }

    /// <summary>Borrar un modelo</summary>
    /// <remarks>Si el modelo tiene consumos no se puede borrar: desactívalo con isActive = false.</remarks>
    /// <param name="id">Id del modelo.</param>
    /// <response code="204">Modelo borrado.</response>
    /// <response code="404">No existe el modelo.</response>
    /// <response code="409">El modelo tiene consumos registrados.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        await models.DeleteAsync(id);
        return NoContent();
    }
}
