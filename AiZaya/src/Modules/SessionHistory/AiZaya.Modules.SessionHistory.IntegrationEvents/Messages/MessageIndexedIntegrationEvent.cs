using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents.Messages;

/// <summary>
/// MessageIndexedIntegrationEvent — сообщение проиндексировано.
/// Публикуется в шину интеграционных событий для модуля инференса.
/// </summary>
public sealed class MessageIndexedIntegrationEvent : IntegrationEvent
{
    public MessageIndexedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string messageId,
        string sessionId,
        int dimension)
        : base(id, occurredOnUtc)
    {
        MessageId = messageId;
        SessionId = sessionId;
        Dimension = dimension;
    }

    public string MessageId { get; init; }
    public string SessionId { get; init; }
    public int Dimension { get; init; }
}
