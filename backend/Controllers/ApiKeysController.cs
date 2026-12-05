using CeresAiManager.Dtos;
using CeresAiManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace CeresAiManager.Controllers;

/// <summary>Gestión de claves concretas. Para listarlas o crearlas se usa /api/users/{id}/keys.</summary>
[ApiController]
[Route("api/keys")]
[Tags("Claves de API")]
[Produces("application/json")]
public class ApiKeysController(IApiKeyService apiKeys) : ControllerBase
{
    /// <summary>Obtener una clave</summary>
    /// <param name="id">Id de la clave.</param>
    /// <response code="200">La clave (sin la clave en claro).</response>
    /// <response code="404">No existe la clave.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiKeyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiKeyResponse>> GetById(int id)
        => Ok(await apiKeys.GetByIdAsync(id));

    /// <summary>Actualizar una clave</summary>
    /// <remarks>Cambia el nombre o la expiración. Con isActive = false se revoca y con true se reactiva.</remarks>
    /// <param name="id">Id de la clave.</param>
    /// <param name="request">Nuevos datos de la clave.</param>
    /// <response code="204">Clave actualizada.</response>
    /// <response code="400">Datos no válidos o fecha de expiración pasada.</response>
    /// <response code="404">No existe la clave.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, ApiKeyUpdateRequest request)
    {
        await apiKeys.UpdateAsync(id, request);
        return NoContent();
    }

    /// <summary>Borrar una clave</summary>
    /// <remarks>Borra también su historial de consumos. Para conservarlo, revócala en lugar de borrarla.</remarks>
    /// <param name="id">Id de la clave.</param>
    /// <response code="204">Clave borrada.</response>
    /// <response code="404">No existe la clave.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        await apiKeys.DeleteAsync(id);
        return NoContent();
    }
}
