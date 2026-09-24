using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.Embedders.IntegrationEvents;

/// <summary>
/// EmbedderActivatedIntegrationEvent — активный эмбеддер сменился (Embedders BC).
/// SessionHistory обновляет дубликат Embedder и запускает проверку индексации в новой размерности.
/// </summary>
public sealed class EmbedderActivatedIntegrationEvent : IntegrationEvent
{
    public EmbedderActivatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid embedderId,
        Guid providerId)
        : base(id, occurredOnUtc)
    {
        EmbedderId = embedderId;
        ProviderId = providerId;
    }

    public Guid EmbedderId { get; init; }

    public Guid ProviderId { get; init; }
}
