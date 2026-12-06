using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace CeresAiManager.Errors;

/// <summary>
/// Convierte cualquier excepción en una respuesta ProblemDetails con el código
/// HTTP adecuado. Así los controladores no necesitan try/catch.
/// </summary>
public class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (status, title, detail) = ex switch
        {
            ApiException api => (api.StatusCode, api.Title, api.Message),

            // Restricciones de PostgreSQL que se escapan a las comprobaciones previas
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } =>
                (StatusCodes.Status409Conflict, "Conflicto", "Ya existe un registro con ese valor único."),
            PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } =>
                (StatusCodes.Status409Conflict, "Conflicto", "El recurso está en uso por otros registros o hace referencia a uno que no existe."),
            PostgresException { SqlState: PostgresErrorCodes.CheckViolation } =>
                (StatusCodes.Status400BadRequest, "Petición no válida", "Algún valor no cumple las restricciones de la base de datos."),

            BadHttpRequestException bad => (bad.StatusCode, "Petición no válida", bad.Message),
            OperationCanceledException when http.RequestAborted.IsCancellationRequested =>
                (499, "Petición cancelada", "El cliente ha cerrado la conexión."),

            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor", null)
        };

        if (status >= 500)
            logger.LogError(ex, "Error no controlado en {Method} {Path}", http.Request.Method, http.Request.Path);

        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };

        if (ex is DailyLimitExceededException limit)
        {
            var seconds = (int)Math.Ceiling((limit.ResetsAtUtc - DateTime.UtcNow).TotalSeconds);
            http.Response.Headers.RetryAfter = Math.Max(1, seconds).ToString();
            problem.Extensions["resetsAtUtc"] = limit.ResetsAtUtc;
        }

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = problem,
            Exception = ex
        });
    }
}
