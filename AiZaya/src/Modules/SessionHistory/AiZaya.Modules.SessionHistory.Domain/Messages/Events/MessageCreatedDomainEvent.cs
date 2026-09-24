using AiZaya.Shared.Domain.Abstractions;

namespace AiZaya.Modules.SessionHistory.Domain.Messages.Events;

/// <summary>
/// MessageCreatedDomainEvent — сообщение сохранено в номинальном хранилище.
/// Триггер создания чанков. Содержит полный контент + toolCalls (JSON),
/// чтобы хендлер чанкинга не загружал Message из репозитория.
/// </summary>
public sealed record MessageCreatedDomainEvent(
    string MessageId,
    string SessionId,
    string Source,
    int Role,
    int Kind,
    string Content,
    string? ToolCalls,
    string ContentHash,
    DateTime Timestamp,
    string? Mode,
    string? ParentMessageId) : DomainEvent;