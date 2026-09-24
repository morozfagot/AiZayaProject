using AiZaya.Shared.Domain.Abstractions;

namespace AiZaya.Modules.SessionHistory.Domain.Chunks.Events;

/// <summary>
/// ChunkCreatedDomainEvent — чанк создан (audit trail).
/// Вектор НЕ входит в событие: он transient, передаётся напрямую в Qdrant-хранилище.
/// </summary>
public sealed record ChunkCreatedDomainEvent(
    string SessionId,
    int ChunkIndex,
    string Source,
    string MessageId,
    string ChunkTextHash,
    int Role,
    DateTime CreatedAt) : DomainEvent;