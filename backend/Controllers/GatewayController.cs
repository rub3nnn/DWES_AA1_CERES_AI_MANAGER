using CeresAiManager.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace CeresAiManager.Controllers;

/// <summary>
/// Endpoint de IA compatible con la Messages API de Anthropic. Se autentica con
/// una clave de la pasarela (sk-ceres-…), no con la clave de Anthropic.
/// </summary>
[ApiController]
[Route("v1")]
[Tags("Pasarela IA")]
[Produces("application/json")]
public class GatewayController(IGatewayService gateway) : ControllerBase
{
    /// <summary>Enviar mensajes al modelo</summary>
    /// <remarks>
    /// Compatible con la Messages API de Anthropic: basta con cambiar la URL base del SDK.
    /// Se autentica con una clave de la pasarela (sk-ceres-…) en la cabecera x-api-key o
    /// Authorization: Bearer. Los tokens se descuentan del límite diario del plan del usuario
    /// y los restantes se devuelven en la cabecera x-remaining-tokens-today.
    /// </remarks>
    /// <param name="request">Modelo, max_tokens, system opcional y mensajes.</param>
    /// <param name="apiKey">Clave de la pasarela (sk-ceres-…).</param>
    /// <param name="authorization">Alternativa a x-api-key: "Bearer sk-ceres-…".</param>
    /// <response code="200">Respuesta del modelo, en formato Anthropic.</response>
    /// <response code="400">Petición mal formada o modelo no disponible.</response>
    /// <response code="401">Falta la clave o no existe.</response>
    /// <response code="403">Clave revocada o expirada, o usuario desactivado.</response>
    /// <response code="429">Límite diario de tokens agotado.</response>
    /// <response code="502">Error del proveedor de IA.</response>
    [HttpPost("messages")]
    [ProducesResponseType<MessagesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<MessagesResponse>> CreateMessage(
        [FromBody] MessagesRequest request,
        [FromHeader(Name = "x-api-key")] string? apiKey,
        [FromHeader(Name = "Authorization")] string? authorization,
        CancellationToken ct)
    {
        var plainKey = apiKey;
        if (string.IsNullOrWhiteSpace(plainKey) && authorization?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true)
            plainKey = authorization["Bearer ".Length..];

        var response = await gateway.SendAsync(plainKey, request, ct);
        Response.Headers["x-remaining-tokens-today"] = response.Gateway.RemainingTokensToday.ToString();
        return Ok(response);
    }
}
