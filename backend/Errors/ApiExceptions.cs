namespace CeresAiManager.Errors;

/// <summary>
/// Excepción de negocio que conoce su código HTTP. El manejador global
/// (GlobalExceptionHandler) la convierte en una respuesta ProblemDetails.
/// </summary>
public abstract class ApiException(int statusCode, string title, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

/// <summary>400: la petición no es válida (parámetros de filtro, modelo no permitido…).</summary>
public class BadRequestException(string message)
    : ApiException(StatusCodes.Status400BadRequest, "Petición no válida", message);

/// <summary>404: el recurso solicitado no existe.</summary>
public class NotFoundException(string message)
    : ApiException(StatusCodes.Status404NotFound, "Recurso no encontrado", message);

/// <summary>409: la operación choca con el estado actual (duplicados, recursos en uso).</summary>
public class ConflictException(string message)
    : ApiException(StatusCodes.Status409Conflict, "Conflicto", message);
