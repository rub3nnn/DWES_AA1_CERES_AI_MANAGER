namespace CeresAiManager.Dtos;

/// <summary>Parámetros de ordenación comunes a los listados.</summary>
public abstract class ListFilter
{
    /// <summary>Campo por el que ordenar. Cada listado admite sus propios valores.</summary>
    public string? SortBy { get; set; }

    /// <summary>"asc" (por defecto) o "desc".</summary>
    public string? Order { get; set; }
}
