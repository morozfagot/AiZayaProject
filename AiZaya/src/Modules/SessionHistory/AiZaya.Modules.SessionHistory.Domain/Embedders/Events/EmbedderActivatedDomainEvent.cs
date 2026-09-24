using AiZaya.Shared.Domain.Abstractions;

namespace AiZaya.Modules.SessionHistory.Domain.Embedders.Events;

/// <summary>
/// EmbedderActivatedDomainEvent — эмбеддер АКТИВИРОВАН (новая модель/размерность).
/// Несёт ProviderId: эмбеддер завязан на провайдере, данные провайдера нужны
/// для обращения к API эмбеддера. Триггер проверки индексации сообщений в новой размерности.
/// Публикуется из хендлера одноимённого ИНТЕГРАЦИОННОГО события (Embedders BC).
/// </summary>
public sealed record EmbedderActivatedDomainEvent(
    Guid EmbedderId,
    Guid ProviderId,
    string ModelName,
    int NewDimension,
    DateTime ActivatedAt) : DomainEvent;