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

/// <summary>401: no se ha enviado clave de API o no existe.</summary>
public class UnauthorizedException(string message)
    : ApiException(StatusCodes.Status401Unauthorized, "No autorizado", message);

/// <summary>403: la clave existe pero no puede usarse (revocada, expirada, usuario inactivo).</summary>
public class ForbiddenException(string message)
    : ApiException(StatusCodes.Status403Forbidden, "Acceso denegado", message);

/// <summary>404: el recurso solicitado no existe.</summary>
public class NotFoundException(string message)
    : ApiException(StatusCodes.Status404NotFound, "Recurso no encontrado", message);

/// <summary>409: la operación choca con el estado actual (duplicados, recursos en uso).</summary>
public class ConflictException(string message)
    : ApiException(StatusCodes.Status409Conflict, "Conflicto", message);

/// <summary>429: el usuario ha agotado su límite diario de tokens.</summary>
public class DailyLimitExceededException(string message, DateTime resetsAtUtc)
    : ApiException(StatusCodes.Status429TooManyRequests, "Límite diario agotado", message)
{
    public DateTime ResetsAtUtc { get; } = resetsAtUtc;
}

/// <summary>502: el proveedor de IA ha fallado o ha rechazado la petición.</summary>
public class AiProviderException(string message, Exception? inner = null)
    : ApiException(StatusCodes.Status502BadGateway, "Error del proveedor de IA", message)
{
    public Exception? Inner { get; } = inner;
}
