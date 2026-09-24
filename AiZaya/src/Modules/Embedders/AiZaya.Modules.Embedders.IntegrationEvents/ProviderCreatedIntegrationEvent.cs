using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.Embedders.IntegrationEvents;

/// <summary>
/// ProviderCreatedIntegrationEvent — провайдер создан (модуль Embedders).
/// Публикуется в шину интеграционных событий для модуля SessionHistory (дублирование данных).
/// </summary>
public sealed class ProviderCreatedIntegrationEvent : IntegrationEvent
{
    public ProviderCreatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid providerId,
        string providerType,
        string baseUrl,
        string? apiKey,
        int timeoutMs,
        int? tokensPerMinute,
        int? requestsPerMinute)
        : base(id, occurredOnUtc)
    {
        ProviderId = providerId;
        ProviderType = providerType;
        BaseUrl = baseUrl;
        ApiKey = apiKey;
        TimeoutMs = timeoutMs;
        TokensPerMinute = tokensPerMinute;
        RequestsPerMinute = requestsPerMinute;
    }

    public Guid ProviderId { get; init; }
    public string ProviderType { get; init; }
    public string BaseUrl { get; init; }
    public string? ApiKey { get; init; }
    public int TimeoutMs { get; init; }
    public int? TokensPerMinute { get; init; }
    public int? RequestsPerMinute { get; init; }
}
