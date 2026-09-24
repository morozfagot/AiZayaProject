using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents;

/// <summary>
/// SessionIndexedIntegrationEvent — сессия проиндексирована.
/// Публикуется в шину интеграционных событий для модуля инференса.
/// </summary>
public sealed class SessionIndexedIntegrationEvent : IntegrationEvent
{
    public SessionIndexedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string sessionId,
        int dimension)
        : base(id, occurredOnUtc)
    {
        SessionId = sessionId;
        Dimension = dimension;
    }

    public string SessionId { get; init; }
    public int Dimension { get; init; }
}
