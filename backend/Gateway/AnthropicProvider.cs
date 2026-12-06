using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using CeresAiManager.Errors;

namespace CeresAiManager.Gateway;

/// <summary>
/// Llama a la Messages API de Anthropic con el SDK oficial, usando la clave del
/// servidor (variable ANTHROPIC_API_KEY). Los usuarios nunca la ven.
/// </summary>
public class AnthropicProvider(AnthropicClient client, ILogger<AnthropicProvider> logger) : IAiProvider
{
    public async Task<AiResult> GenerateAsync(AiRequest request, CancellationToken ct)
    {
        var parameters = new MessageCreateParams
        {
            Model = request.Model,
            MaxTokens = request.MaxTokens,
            Messages = request.Messages.Select(ToMessageParam).ToList(),
        };
        if (!string.IsNullOrWhiteSpace(request.System))
            parameters = parameters with { System = request.System };

        Message response;
        try
        {
            response = await client.Messages.Create(parameters, ct);
        }
        catch (AnthropicBadRequestException ex)
        {
            // Normalmente es culpa de la petición (p. ej. roles mal alternados).
            throw new BadRequestException($"Anthropic ha rechazado la petición: {ex.Message}");
        }
        catch (AnthropicNotFoundException ex)
        {
            logger.LogWarning(ex, "Modelo {Model} no encontrado en Anthropic", request.Model);
            throw new AiProviderException($"Anthropic no reconoce el modelo '{request.Model}'.", ex);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            logger.LogError(ex, "La clave de Anthropic del servidor no es válida");
            throw new AiProviderException("La pasarela no está bien configurada con el proveedor.", ex);
        }
        catch (AnthropicRateLimitException ex)
        {
            throw new AiProviderException("El proveedor de IA está saturado. Inténtalo más tarde.", ex);
        }
        catch (AnthropicServiceException ex)
        {
            logger.LogError(ex, "Error de Anthropic");
            throw new AiProviderException("El proveedor de IA ha devuelto un error.", ex);
        }
        catch (AnthropicIOException ex)
        {
            throw new AiProviderException("No se ha podido conectar con el proveedor de IA.", ex);
        }

        // Las respuestas pueden traer bloques de razonamiento: solo devolvemos el texto.
        var text = string.Concat(response.Content
            .Select(b => b.Value)
            .OfType<Anthropic.Models.Messages.TextBlock>()
            .Select(t => t.Text));

        return new AiResult(
            response.ID,
            request.Model,
            text,
            // El SDK serializa el enum con comillas ("\"end_turn\""): se quitan.
            response.StopReason?.ToString()?.Trim('"'),
            (int)response.Usage.InputTokens,
            (int)response.Usage.OutputTokens);
    }

    private static MessageParam ToMessageParam(AiMessage message) => message.Role == "assistant"
        ? new AssistantMessageParam { Content = message.Text }
        : new UserMessageParam { Content = message.Text };
}
