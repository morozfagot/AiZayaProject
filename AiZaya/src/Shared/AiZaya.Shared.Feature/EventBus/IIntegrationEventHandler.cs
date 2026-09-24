namespace AiZaya.Shared.Feature.EventBus;

/// <summary>
/// IIntegrationEventHandler — консумер интеграционных событий (Evently-паттерн).
/// Регистрация через IntegrationEventHandlersFactory (Inbox).
/// </summary>
public interface IIntegrationEventHandler<in TIntegrationEvent> : IIntegrationEventHandler
    where TIntegrationEvent : IIntegrationEvent
{
    Task Handle(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}

public interface IIntegrationEventHandler
{
    Task Handle(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}