using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents.Sessions;

/// <summary>
/// SessionsIndexedIntegrationEvent — все сессии проиндексированы.
/// Публикуется в шину интеграционных событий для других BC (например, Orchestrator 15.8).
/// </summary>
public sealed class SessionsIndexedIntegrationEvent : IntegrationEvent
{
    public SessionsIndexedIntegrationEvent()
        : base(Guid.NewGuid(), DateTime.UtcNow)
    {
    }
}
