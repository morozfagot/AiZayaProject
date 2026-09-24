using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.Embedders.IntegrationEvents;

/// <summary>
/// EmbedderCreatedIntegrationEvent — новый эмбеддер создан (Embedders BC).
/// SessionHistory обновляет дубликат Embedder.
/// </summary>
public sealed class EmbedderCreatedIntegrationEvent : IntegrationEvent
{
    public EmbedderCreatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid embedderId,
        Guid providerId,
        string modelName,
        int dimension)
        : base(id, occurredOnUtc)
    {
        EmbedderId = embedderId;
        ProviderId = providerId;
        ModelName = modelName;
        Dimension = dimension;
    }

    public Guid EmbedderId { get; init; }

    public Guid ProviderId { get; init; }

    public string ModelName { get; init; }

    public int Dimension { get; init; }
}
