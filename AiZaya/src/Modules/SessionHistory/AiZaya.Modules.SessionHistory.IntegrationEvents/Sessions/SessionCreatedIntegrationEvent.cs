using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents.Sessions;

/// <summary>
/// SessionCreatedIntegrationEvent — сессия создана.
/// Публикуется в шину интеграционных событий для модуля инференса.
/// </summary>
public sealed class SessionCreatedIntegrationEvent : IntegrationEvent
{
    public SessionCreatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string sessionId,
        string sessionName,
        string workspacePath)
        : base(id, occurredOnUtc)
    {
        SessionId = sessionId;
        SessionName = sessionName;
        WorkspacePath = workspacePath;
    }

    public string SessionId { get; init; }
    public string SessionName { get; init; }
    public string WorkspacePath { get; init; }
}
