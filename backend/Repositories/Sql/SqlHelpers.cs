using CeresAiManager.Dtos;
using CeresAiManager.Errors;
using Npgsql;

namespace CeresAiManager.Repositories.Sql;

/// <summary>
/// Construye cláusulas WHERE con parámetros opcionales: si el valor es null,
/// la condición no se añade. Evita concatenar valores en el SQL.
/// </summary>
public sealed class SqlFilter
{
    private readonly List<string> _conditions = [];
    private readonly List<NpgsqlParameter> _parameters = [];

    public SqlFilter Where(string condition, string parameter, object? value)
    {
        if (value is null || value is string s && string.IsNullOrWhiteSpace(s))
            return this;

        _conditions.Add(condition);
        _parameters.Add(new NpgsqlParameter(parameter, value));
        return this;
    }

    public string Clause => _conditions.Count == 0 ? "" : " WHERE " + string.Join(" AND ", _conditions);

    public void ApplyTo(NpgsqlCommand cmd)
    {
        foreach (var p in _parameters)
            cmd.Parameters.Add(p);
    }
}

public static class Sorting
{
    /// <summary>
    /// Traduce "sortBy"/"order" a un ORDER BY seguro. ORDER BY no admite
    /// parámetros, así que solo se aceptan los campos de la lista blanca.
    /// </summary>
    public static string Resolve(ListFilter filter, IReadOnlyDictionary<string, string> columns, string defaultField)
    {
        var field = string.IsNullOrWhiteSpace(filter.SortBy) ? defaultField : filter.SortBy.Trim();
        if (!columns.TryGetValue(field, out var column))
            throw new BadRequestException(
                $"No se puede ordenar por '{field}'. Valores admitidos: {string.Join(", ", columns.Keys)}.");

        var direction = filter.Order?.Trim().ToLowerInvariant() switch
        {
            null or "" or "asc" => "ASC",
            "desc" => "DESC",
            _ => throw new BadRequestException("El orden debe ser 'asc' o 'desc'.")
        };

        return $" ORDER BY {column} {direction}";
    }

    /// <summary>Diccionario sin distinguir mayúsculas para los nombres de campo.</summary>
    public static Dictionary<string, string> Fields(params (string Field, string Column)[] pairs)
        => pairs.ToDictionary(p => p.Field, p => p.Column, StringComparer.OrdinalIgnoreCase);
}

public static class ReaderExtensions
{
    public static T Get<T>(this NpgsqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? default! : r.GetFieldValue<T>(i);
    }

    public static DateTime? GetNullableDateTime(this NpgsqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetFieldValue<DateTime>(i);
    }

    /// <summary>Las columnas son TIMESTAMPTZ: Npgsql exige fechas en UTC.</summary>
    public static DateTime? AsUtc(this DateTime? date) => date?.AsUtc();

    public static DateTime AsUtc(this DateTime date) => date.Kind switch
    {
        DateTimeKind.Utc => date,
        DateTimeKind.Local => date.ToUniversalTime(),
        _ => DateTime.SpecifyKind(date, DateTimeKind.Utc)
    };
}
