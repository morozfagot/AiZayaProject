using AiZaya.Shared.Feature.EventBus;

namespace AiZaya.Modules.SessionHistory.IntegrationEvents;

/// <summary>
/// SessionHistoryIndexedIntegrationEvent — ЕДИНОЕ интеграционное событие модуля SessionHistory.
/// Публикуется когда ВСЕ сессии проиндексированы в размерности (проверяется перед публикацией).
/// Получатели: KnowledgeIndexing, Orchestrator (15.8).
/// Определено в отдельной библиотеке классов (Evently-паттерн), чтобы другие модули
/// могли потреблять его без зависимости от Domain модуля-источника.
/// </summary>
public sealed class SessionHistoryIndexedIntegrationEvent : IntegrationEvent 
{
    public SessionHistoryIndexedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string sessionId, 
        string source,
        int dimension)
        : base(id, occurredOnUtc)
    {
        SessionId = sessionId;
        Source = source;
        Dimension = dimension;
    }

    public string SessionId { get; init; }

    public string Source { get; init; }

    public int Dimension { get; init; }
}