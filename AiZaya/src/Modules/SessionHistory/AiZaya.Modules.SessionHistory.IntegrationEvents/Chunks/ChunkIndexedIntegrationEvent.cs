using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents.Chunks;

/// <summary>
/// ChunkIndexedIntegrationEvent — чанк проиндексирован.
/// Публикуется в шину интеграционных событий для модуля инференса.
/// </summary>
public sealed class ChunkIndexedIntegrationEvent : IntegrationEvent
{
    public ChunkIndexedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string chunkId,
        string sessionId,
        string messageId,
        int dimension)
        : base(id, occurredOnUtc)
    {
        ChunkId = chunkId;
        SessionId = sessionId;
        MessageId = messageId;
        Dimension = dimension;
    }

    public string ChunkId { get; init; }
    public string SessionId { get; init; }
    public string MessageId { get; init; }
    public int Dimension { get; init; }
}
