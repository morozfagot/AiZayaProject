using AiZaya.Shared.Domain.Abstractions;

namespace AiZaya.Modules.SessionHistory.Domain.Chunks.Events;

/// <summary>
/// ChunkIndexedDomainEvent — чанк проиндексирован в размерности (вектор записан в Qdrant).
/// Триггерит ChunkIndexedDomainEventHandler: проверка «все ли чанки MessageId
/// проиндексированы в Dimension» → Message.AddIndexedDimension.
/// </summary>
public sealed record ChunkIndexedDomainEvent(
    string SessionId,
    int ChunkIndex,
    string MessageId,
    int Dimension,
    DateTime IndexedAt) : DomainEvent;