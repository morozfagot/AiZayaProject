using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents.Chunks;

/// <summary>
/// ChunkCreatedIntegrationEvent — чанк создан.
/// Публикуется в шину интеграционных событий для модуля инференса.
/// </summary>
public sealed class ChunkCreatedIntegrationEvent : IntegrationEvent
{
    public ChunkCreatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string chunkId,
        string sessionId,
        string messageId,
        int chunkIndex,
        string source,
        int role)
        : base(id, occurredOnUtc)
    {
        ChunkId = chunkId;
        SessionId = sessionId;
        MessageId = messageId;
        ChunkIndex = chunkIndex;
        Source = source;
        Role = role;
    }

    public string ChunkId { get; init; }
    public string SessionId { get; init; }
    public string MessageId { get; init; }
    public int ChunkIndex { get; init; }
    public string Source { get; init; }
    public int Role { get; init; }
}
