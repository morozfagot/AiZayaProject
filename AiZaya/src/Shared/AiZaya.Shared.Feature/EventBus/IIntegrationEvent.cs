namespace AiZaya.Shared.Feature.EventBus;

/// <summary>
/// IIntegrationEvent — интеграционное событие (межмодульная шина).
/// Определяется в ОТДЕЛЬНОЙ библиотеке классов модуля (Evently-паттерн),
/// публикуется через <see cref="IEventBus"/> из Feature-хендлеров.
/// </summary>
public interface IIntegrationEvent
{
    Guid Id { get; }

    DateTime OccurredOnUtc { get; }
}