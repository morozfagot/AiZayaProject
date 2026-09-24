namespace AiZaya.Shared.Feature.EventBus;

/// <summary>
/// IEventBus — публикация интеграционных событий (Evently-паттерн).
/// Реализация в AiZaya.Shared.Infrastructure пишет событие в Outbox.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default)
        where T : IIntegrationEvent;
}