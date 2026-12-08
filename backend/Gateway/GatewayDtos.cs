using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CeresAiManager.Gateway;

/// <summary>
/// Cuerpo de POST /v1/messages. Sigue el formato de la Messages API de Anthropic
/// (snake_case), para que cualquier cliente o SDK de Anthropic funcione cambiando
/// solo la URL base. Los campos que no se usan se ignoran.
/// </summary>
public class MessagesRequest
{
    [Required(ErrorMessage = "El campo 'model' es obligatorio.")]
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [Range(1, 64000, ErrorMessage = "'max_tokens' debe estar entre 1 y 64000.")]
    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; set; }

    /// <summary>Texto, o lista de bloques {"type":"text","text":...}.</summary>
    [JsonPropertyName("system")]
    public JsonElement? System { get; set; }

    [Required(ErrorMessage = "El campo 'messages' es obligatorio.")]
    [MinLength(1, ErrorMessage = "Debe haber al menos un mensaje.")]
    [MaxLength(200, ErrorMessage = "No se admiten más de 200 mensajes.")]
    [JsonPropertyName("messages")]
    public List<InputMessage> Messages { get; set; } = [];

    [JsonPropertyName("stream")]
    public bool Stream { get; set; }
}

public class InputMessage
{
    [Required(ErrorMessage = "Cada mensaje necesita 'role'.")]
    [RegularExpression("^(user|assistant)$", ErrorMessage = "'role' debe ser 'user' o 'assistant'.")]
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    /// <summary>Texto, o lista de bloques {"type":"text","text":...}.</summary>
    [JsonPropertyName("content")]
    public JsonElement Content { get; set; }
}

/// <summary>Respuesta con el mismo formato que la Messages API de Anthropic.</summary>
public class MessagesResponse
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("type")] public string Type { get; set; } = "message";
    [JsonPropertyName("role")] public string Role { get; set; } = "assistant";
    [JsonPropertyName("model")] public string Model { get; set; } = string.Empty;
    [JsonPropertyName("content")] public List<TextBlock> Content { get; set; } = [];
    [JsonPropertyName("stop_reason")] public string? StopReason { get; set; }
    [JsonPropertyName("stop_sequence")] public string? StopSequence { get; set; }
    [JsonPropertyName("usage")] public TokenUsage Usage { get; set; } = new();

    /// <summary>Datos propios de la pasarela (los clientes de Anthropic los ignoran).</summary>
    [JsonPropertyName("gateway")] public GatewayInfo Gateway { get; set; } = new();
}

public class TextBlock
{
    [JsonPropertyName("type")] public string Type { get; set; } = "text";
    [JsonPropertyName("text")] public string Text { get; set; } = string.Empty;
}

public class TokenUsage
{
    [JsonPropertyName("input_tokens")] public int InputTokens { get; set; }
    [JsonPropertyName("output_tokens")] public int OutputTokens { get; set; }
}

public class GatewayInfo
{
    [JsonPropertyName("usage_record_id")] public int UsageRecordId { get; set; }
    [JsonPropertyName("cost")] public decimal Cost { get; set; }
    [JsonPropertyName("remaining_tokens_today")] public long RemainingTokensToday { get; set; }
    [JsonPropertyName("applied_max_tokens")] public int AppliedMaxTokens { get; set; }
}
