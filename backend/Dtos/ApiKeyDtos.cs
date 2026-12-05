using System.ComponentModel.DataAnnotations;
using CeresAiManager.Models;

namespace CeresAiManager.Dtos;

public class ApiKeyRequest
{
    [Required(ErrorMessage = "El nombre de la clave es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Opcional. Fecha (UTC) a partir de la cual la clave deja de funcionar.</summary>
    public DateTime? ExpiresAt { get; set; }
}

public class ApiKeyUpdateRequest : ApiKeyRequest
{
    public bool IsActive { get; set; } = true;
}

public class ApiKeyResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Hint { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }

    public static ApiKeyResponse From(ApiKey key) => Fill(new ApiKeyResponse(), key);

    protected static T Fill<T>(T response, ApiKey key) where T : ApiKeyResponse
    {
        response.Id = key.Id;
        response.UserId = key.UserId;
        response.Name = key.Name;
        response.Hint = key.Hint;
        response.IsActive = key.IsActive;
        response.CreatedAt = key.CreatedAt;
        response.ExpiresAt = key.ExpiresAt;
        response.LastUsedAt = key.LastUsedAt;
        return response;
    }
}

/// <summary>Respuesta al crear una clave: es la única vez que se devuelve en claro.</summary>
public class CreatedApiKeyResponse : ApiKeyResponse
{
    public string Key { get; set; } = string.Empty;
    public string Warning { get; set; } = "Guarda esta clave ahora: no se volverá a mostrar.";

    public static CreatedApiKeyResponse From(ApiKey key, string plainKey)
    {
        var response = Fill(new CreatedApiKeyResponse(), key);
        response.Key = plainKey;
        return response;
    }
}
