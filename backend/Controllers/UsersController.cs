using CeresAiManager.Dtos;
using CeresAiManager.Models;
using CeresAiManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace CeresAiManager.Controllers;

[ApiController]
[Route("api/users")]
[Tags("Usuarios")]
[Produces("application/json")]
public class UsersController(
    IUserService users,
    IApiKeyService apiKeys,
    IUsageService usage) : ControllerBase
{
    /// <summary>Listar usuarios</summary>
    /// <remarks>Filtros: search (nombre o email), planId, isActive. Ordenable por: name, email, plan, createdAt.</remarks>
    /// <response code="200">Usuarios que cumplen los filtros.</response>
    /// <response code="400">Campo de ordenación no válido.</response>
    [HttpGet]
    [ProducesResponseType<List<User>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<User>>> GetAll([FromQuery] UserFilter filter)
        => Ok(await users.GetAllAsync(filter));

    /// <summary>Obtener un usuario</summary>
    /// <param name="id">Id del usuario.</param>
    /// <response code="200">El usuario.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<User>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<User>> GetById(int id)
        => Ok(await users.GetByIdAsync(id));

    /// <summary>Crear un usuario</summary>
    /// <remarks>El plan tiene que existir y estar activo.</remarks>
    /// <response code="201">Usuario creado.</response>
    /// <response code="400">Datos no válidos o plan no asignable.</response>
    /// <response code="409">Ya existe un usuario con ese email.</response>
    [HttpPost]
    [ProducesResponseType<User>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<User>> Create(UserRequest request)
    {
        var created = await users.AddAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Actualizar un usuario</summary>
    /// <param name="id">Id del usuario.</param>
    /// <param name="request">Nuevos datos del usuario.</param>
    /// <response code="204">Usuario actualizado.</response>
    /// <response code="400">Datos no válidos o plan no asignable.</response>
    /// <response code="404">No existe el usuario.</response>
    /// <response code="409">Ya existe otro usuario con ese email.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UserRequest request)
    {
        await users.UpdateAsync(id, request);
        return NoContent();
    }

    /// <summary>Borrar un usuario</summary>
    /// <remarks>Borra también sus claves y su historial de consumos.</remarks>
    /// <param name="id">Id del usuario.</param>
    /// <response code="204">Usuario borrado.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        await users.DeleteAsync(id);
        return NoContent();
    }

    /// <summary>Listar claves de un usuario</summary>
    /// <remarks>Nunca devuelve la clave en claro, solo una pista con sus últimos caracteres.</remarks>
    /// <param name="id">Id del usuario.</param>
    /// <param name="isActive">true = solo activas, false = solo revocadas.</param>
    /// <response code="200">Claves del usuario.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpGet("{id:int}/keys")]
    [ProducesResponseType<List<ApiKeyResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ApiKeyResponse>>> GetKeys(int id, [FromQuery] bool? isActive)
        => Ok(await apiKeys.GetByUserAsync(id, isActive));

    /// <summary>Crear una clave para un usuario</summary>
    /// <remarks>La clave en claro (sk-ceres-…) solo aparece en esta respuesta: después solo se guarda su hash.</remarks>
    /// <param name="id">Id del usuario.</param>
    /// <param name="request">Nombre y expiración opcional.</param>
    /// <response code="201">Clave creada, con la clave en claro.</response>
    /// <response code="400">Datos no válidos o fecha de expiración pasada.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpPost("{id:int}/keys")]
    [ProducesResponseType<CreatedApiKeyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreatedApiKeyResponse>> CreateKey(int id, ApiKeyRequest request)
    {
        var created = await apiKeys.CreateAsync(id, request);
        return CreatedAtAction(nameof(ApiKeysController.GetById), "ApiKeys", new { id = created.Id }, created);
    }

    /// <summary>Listar consumos de un usuario</summary>
    /// <remarks>Filtros: aiModelId, apiKeyId, from, to. Ordenable por: createdAt, cost, tokens, duration. Por defecto, los más recientes primero.</remarks>
    /// <param name="id">Id del usuario.</param>
    /// <param name="filter">Filtros del listado.</param>
    /// <response code="200">Consumos del usuario.</response>
    /// <response code="400">Filtros u ordenación no válidos.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpGet("{id:int}/usage")]
    [ProducesResponseType<List<UsageRecord>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UsageRecord>>> GetUsage(int id, [FromQuery] UsageFilter filter)
        => Ok(await usage.GetByUserAsync(id, filter));

    /// <summary>Consultar el uso de hoy de un usuario</summary>
    /// <remarks>Tokens consumidos hoy frente al límite diario del plan. El contador se reinicia a las 00:00 UTC.</remarks>
    /// <param name="id">Id del usuario.</param>
    /// <response code="200">Uso de hoy.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpGet("{id:int}/usage/today")]
    [ProducesResponseType<TodayUsageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodayUsageResponse>> GetTodayUsage(int id)
        => Ok(await usage.GetTodayAsync(id));
}
