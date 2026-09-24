using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents.Messages;

/// <summary>
/// MessageCreatedIntegrationEvent — сообщение создано.
/// Публикуется в шину интеграционных событий для модуля инференса.
/// </summary>
public sealed class MessageCreatedIntegrationEvent : IntegrationEvent
{
    public MessageCreatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string messageId,
        string sessionId,
        int role,
        int kind,
        string content)
        : base(id, occurredOnUtc)
    {
        MessageId = messageId;
        SessionId = sessionId;
        Role = role;
        Kind = kind;
        Content = content;
    }

    public string MessageId { get; init; }
    public string SessionId { get; init; }
    public int Role { get; init; }
    public int Kind { get; init; }
    public string Content { get; init; }
}
