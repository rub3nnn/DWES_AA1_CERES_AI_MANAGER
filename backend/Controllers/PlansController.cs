using CeresAiManager.Dtos;
using CeresAiManager.Models;
using CeresAiManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace CeresAiManager.Controllers;

[ApiController]
[Route("api/plans")]
[Tags("Planes")]
[Produces("application/json")]
public class PlansController(IPlanService plans, IUserService users) : ControllerBase
{
    /// <summary>Listar planes</summary>
    /// <remarks>Filtros: name, isActive, minDailyLimit. Ordenable por: name, dailyLimit, price, createdAt.</remarks>
    /// <response code="200">Planes que cumplen los filtros.</response>
    /// <response code="400">Campo de ordenación no válido.</response>
    [HttpGet]
    [ProducesResponseType<List<Plan>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<Plan>>> GetAll([FromQuery] PlanFilter filter)
        => Ok(await plans.GetAllAsync(filter));

    /// <summary>Obtener un plan</summary>
    /// <param name="id">Id del plan.</param>
    /// <response code="200">El plan.</response>
    /// <response code="404">No existe el plan.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<Plan>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Plan>> GetById(int id)
        => Ok(await plans.GetByIdAsync(id));

    /// <summary>Listar usuarios de un plan</summary>
    /// <remarks>Admite los mismos filtros y ordenación que el listado de usuarios.</remarks>
    /// <param name="id">Id del plan.</param>
    /// <param name="filter">Filtros del listado.</param>
    /// <response code="200">Usuarios del plan.</response>
    /// <response code="404">No existe el plan.</response>
    [HttpGet("{id:int}/users")]
    [ProducesResponseType<List<User>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<User>>> GetUsers(int id, [FromQuery] UserFilter filter)
        => Ok(await users.GetByPlanAsync(id, filter));

    /// <summary>Crear un plan</summary>
    /// <response code="201">Plan creado.</response>
    /// <response code="400">Datos no válidos.</response>
    /// <response code="409">Ya existe un plan con ese nombre.</response>
    [HttpPost]
    [ProducesResponseType<Plan>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Plan>> Create(PlanRequest request)
    {
        var created = await plans.AddAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Actualizar un plan</summary>
    /// <param name="id">Id del plan.</param>
    /// <param name="request">Nuevos datos del plan.</param>
    /// <response code="204">Plan actualizado.</response>
    /// <response code="400">Datos no válidos.</response>
    /// <response code="404">No existe el plan.</response>
    /// <response code="409">Ya existe otro plan con ese nombre.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, PlanRequest request)
    {
        await plans.UpdateAsync(id, request);
        return NoContent();
    }

    /// <summary>Borrar un plan</summary>
    /// <param name="id">Id del plan.</param>
    /// <response code="204">Plan borrado.</response>
    /// <response code="404">No existe el plan.</response>
    /// <response code="409">El plan todavía tiene usuarios.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        await plans.DeleteAsync(id);
        return NoContent();
    }
}
