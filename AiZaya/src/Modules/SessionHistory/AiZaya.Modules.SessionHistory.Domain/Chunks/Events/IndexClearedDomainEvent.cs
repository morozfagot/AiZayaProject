using AiZaya.Shared.Domain.Abstractions;

namespace AiZaya.Modules.SessionHistory.Domain.Chunks.Events;

/// <summary>
/// IndexClearedDomainEvent — индекс чанка очищен в размерности (кнопка "Очистить").
public sealed record IndexClearedDomainEvent(
    string SessionId,
    int Dimension,
    DateTime ClearedAt) : DomainEvent;