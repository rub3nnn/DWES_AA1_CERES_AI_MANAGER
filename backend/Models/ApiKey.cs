namespace CeresAiManager.Models;

public class ApiKey
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Fragmento visible de la clave (ej. "sk-ceres-…a1b2"), nunca la clave completa.</summary>
    public string Hint { get; set; } = string.Empty;

    /// <summary>SHA-256 de la clave en hexadecimal. No se expone en la API.</summary>
    public string Hash { get; set; } = string.Empty;

    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }

    public bool IsExpired(DateTime nowUtc) => ExpiresAt is { } expiresAt && expiresAt <= nowUtc;
}
