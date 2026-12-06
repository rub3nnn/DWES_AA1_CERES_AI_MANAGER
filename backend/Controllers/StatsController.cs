using CeresAiManager.Dtos;
using CeresAiManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace CeresAiManager.Controllers;

[ApiController]
[Route("api/stats")]
[Tags("Estadísticas")]
[Produces("application/json")]
public class StatsController(IStatsService stats) : ControllerBase
{
    /// <summary>Consumo por modelo</summary>
    /// <remarks>Peticiones, tokens, coste total y medio, y duración media de cada modelo.</remarks>
    /// <param name="from">Desde esta fecha (incluida), en UTC.</param>
    /// <param name="to">Hasta esta fecha (excluida), en UTC.</param>
    /// <response code="200">Totales por modelo, del más caro al más barato.</response>
    /// <response code="400">Rango de fechas no válido.</response>
    [HttpGet("usage-by-model")]
    [ProducesResponseType<List<UsageByModelResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<UsageByModelResponse>>> GetUsageByModel(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to)
        => Ok(await stats.GetUsageByModelAsync(from, to));

    /// <summary>Usuarios que más consumen</summary>
    /// <param name="limit">Cuántos usuarios devolver (1-100).</param>
    /// <param name="from">Desde esta fecha (incluida), en UTC.</param>
    /// <param name="to">Hasta esta fecha (excluida), en UTC.</param>
    /// <response code="200">Usuarios ordenados por tokens consumidos.</response>
    /// <response code="400">Límite o rango de fechas no válido.</response>
    [HttpGet("top-users")]
    [ProducesResponseType<List<TopUserResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<TopUserResponse>>> GetTopUsers(
        [FromQuery] int limit = 5, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
        => Ok(await stats.GetTopUsersAsync(limit, from, to));

    /// <summary>Uso por día</summary>
    /// <remarks>Peticiones, tokens y coste de cada día (UTC). Los días sin consumo no aparecen.</remarks>
    /// <param name="days">Número de días hacia atrás, incluido hoy (1-365).</param>
    /// <response code="200">Totales por día.</response>
    /// <response code="400">Número de días no válido.</response>
    [HttpGet("daily-usage")]
    [ProducesResponseType<List<DailyUsageResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<DailyUsageResponse>>> GetDailyUsage([FromQuery] int days = 7)
        => Ok(await stats.GetDailyUsageAsync(days));
}
