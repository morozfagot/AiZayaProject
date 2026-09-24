namespace AiZaya.Shared.Feature.EventBus;

/// <summary>
/// IntegrationEvent — базовый класс интеграционных событий (Evently-паттерн).
/// Интеграционные события определяются в отдельной библиотеке классов модуля
/// (например, AiZaya.Modules.SessionHistory.IntegrationEvents).
/// </summary>
public abstract class IntegrationEvent : IIntegrationEvent
{
    protected IntegrationEvent(Guid id, DateTime occurredOnUtc)
    {
        Id = id;
        OccurredOnUtc = occurredOnUtc;
    }

    public Guid Id { get; init; }

    public DateTime OccurredOnUtc { get; init; }
}