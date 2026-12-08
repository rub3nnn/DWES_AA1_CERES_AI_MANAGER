namespace CeresAiManager.Gateway;

public record AiMessage(string Role, string Text);

public record AiRequest(string Model, int MaxTokens, string? System, IReadOnlyList<AiMessage> Messages);

public record AiResult(
    string Id,
    string Model,
    string Text,
    string? StopReason,
    int InputTokens,
    int OutputTokens);

/// <summary>Proveedor que genera la respuesta (implementado por AnthropicProvider).</summary>
public interface IAiProvider
{
    Task<AiResult> GenerateAsync(AiRequest request, CancellationToken ct);
}
