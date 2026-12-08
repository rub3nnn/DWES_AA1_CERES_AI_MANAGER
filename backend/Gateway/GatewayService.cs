using System.Diagnostics;
using System.Text.Json;
using CeresAiManager.Errors;
using CeresAiManager.Models;
using CeresAiManager.Repositories;
using CeresAiManager.Services;

namespace CeresAiManager.Gateway;

public interface IGatewayService
{
    Task<MessagesResponse> SendAsync(string? plainKey, MessagesRequest request, CancellationToken ct);
}

/// <summary>
/// Núcleo de la pasarela: identifica al usuario por su clave, aplica el límite
/// diario de su plan, reenvía la petición al proveedor y registra el consumo.
/// </summary>
public class GatewayService(
    IApiKeyRepository keys,
    IUserRepository users,
    IPlanRepository plans,
    IAiModelRepository models,
    IUsageRepository usage,
    IAiProvider provider,
    TimeProvider clock) : IGatewayService
{
    public async Task<MessagesResponse> SendAsync(string? plainKey, MessagesRequest request, CancellationToken ct)
    {
        // 1. Validar el contenido antes de gastar consultas
        if (request.Stream)
            throw new BadRequestException("El streaming todavía no está soportado: envía 'stream': false.");
        var messages = request.Messages.Select(m => new AiMessage(m.Role, ExtractText(m.Content, "content"))).ToList();
        var system = request.System is { } s ? ExtractText(s, "system") : null;

        // 2. Identificar al usuario por la clave
        var key = await AuthenticateAsync(plainKey);
        var user = (await users.GetByIdAsync(key.UserId))!;
        if (!user.IsActive)
            throw new ForbiddenException("El usuario de esta clave está desactivado.");
        var plan = (await plans.GetByIdAsync(user.PlanId))!;

        // 3. Comprobar el modelo
        var model = await models.GetByIdentifierAsync(request.Model)
            ?? throw new BadRequestException($"El modelo '{request.Model}' no está disponible en esta pasarela.");
        if (!model.IsActive)
            throw new BadRequestException($"El modelo '{request.Model}' está desactivado.");

        // 4. Límite diario: si no queda nada, 429; si queda poco, se recorta max_tokens
        var (startOfDay, resetsAt) = DailyWindow.Today(clock);
        var (usedToday, _, _) = await usage.GetTotalsSinceAsync(user.Id, startOfDay);
        var remaining = plan.DailyTokenLimit - usedToday;
        if (remaining <= 0)
            throw new DailyLimitExceededException(
                $"Has consumido {usedToday} de {plan.DailyTokenLimit} tokens del plan '{plan.Name}' hoy.", resetsAt);
        var maxTokens = (int)Math.Min(request.MaxTokens, remaining);

        // 5. Llamar al proveedor y registrar el consumo
        var stopwatch = Stopwatch.StartNew();
        var result = await provider.GenerateAsync(new AiRequest(model.Identifier, maxTokens, system, messages), ct);
        stopwatch.Stop();

        var record = await usage.AddAsync(new UsageRecord
        {
            ApiKeyId = key.Id,
            AiModelId = model.Id,
            InputTokens = result.InputTokens,
            OutputTokens = result.OutputTokens,
            Cost = model.CalculateCost(result.InputTokens, result.OutputTokens),
            DurationMs = (int)stopwatch.ElapsedMilliseconds
        });
        await keys.MarkUsedAsync(key.Id, clock.GetUtcNow().UtcDateTime);

        return new MessagesResponse
        {
            Id = result.Id,
            Model = result.Model,
            Content = [new TextBlock { Text = result.Text }],
            StopReason = result.StopReason,
            Usage = new TokenUsage { InputTokens = result.InputTokens, OutputTokens = result.OutputTokens },
            Gateway = new GatewayInfo
            {
                UsageRecordId = record.Id,
                Cost = record.Cost,
                RemainingTokensToday = Math.Max(0, remaining - record.TotalTokens),
                AppliedMaxTokens = maxTokens
            }
        };
    }

    private async Task<ApiKey> AuthenticateAsync(string? plainKey)
    {
        if (string.IsNullOrWhiteSpace(plainKey))
            throw new UnauthorizedException("Falta la clave de API (cabecera 'x-api-key' o 'Authorization: Bearer').");

        var key = await keys.GetByHashAsync(ApiKeyService.ComputeHash(plainKey.Trim()))
            ?? throw new UnauthorizedException("La clave de API no es válida.");

        if (!key.IsActive)
            throw new ForbiddenException("Esta clave de API está revocada.");
        if (key.IsExpired(clock.GetUtcNow().UtcDateTime))
            throw new ForbiddenException("Esta clave de API ha expirado.");
        return key;
    }

    /// <summary>
    /// Acepta el contenido como texto o como lista de bloques de texto, igual que
    /// la API de Anthropic. Otros tipos de bloque (imágenes…) no se admiten.
    /// </summary>
    private static string ExtractText(JsonElement content, string field)
    {
        switch (content.ValueKind)
        {
            case JsonValueKind.String:
                var text = content.GetString()!;
                if (string.IsNullOrWhiteSpace(text))
                    throw new BadRequestException($"'{field}' no puede estar vacío.");
                return text;

            case JsonValueKind.Array:
                var parts = new List<string>();
                foreach (var block in content.EnumerateArray())
                {
                    if (block.ValueKind != JsonValueKind.Object
                        || !block.TryGetProperty("type", out var type) || type.GetString() != "text"
                        || !block.TryGetProperty("text", out var t) || t.ValueKind != JsonValueKind.String)
                        throw new BadRequestException($"'{field}' solo admite bloques de tipo 'text'.");
                    parts.Add(t.GetString()!);
                }
                if (parts.Count == 0)
                    throw new BadRequestException($"'{field}' no puede estar vacío.");
                return string.Join("\n", parts);

            default:
                throw new BadRequestException($"'{field}' debe ser un texto o una lista de bloques de texto.");
        }
    }
}
