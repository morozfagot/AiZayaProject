using AiZaya.Shared.Domain.Abstractions;

namespace AiZaya.Modules.SessionHistory.Domain.Messages.Events;

/// <summary>
/// MessageIndexClearedDomainEvent — индекс сообщения очищен в размерности (кнопка "Очистить").
/// </summary>
public sealed record MessageIndexClearedDomainEvent(
    string MessageId,
    string SessionId,
    int Dimension,
    DateTime ClearedAt) : DomainEvent;