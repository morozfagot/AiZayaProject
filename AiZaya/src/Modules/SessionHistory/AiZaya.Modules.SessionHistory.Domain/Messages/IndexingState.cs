using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Messages;

/// <summary>
/// IndexingState — ЕДИНЫЙ статус индексации для всех агрегатов SessionHistory:
/// Message, Chunk и Session. Заменяет дубли IndexingStatus (Messages) и SessionState (Sessions).
/// UI индикаторы: серый/желтый/зеленый/красный.
/// </summary>
public enum IndexingState
{
    Pending = 0,
    Indexing = 1,
    Indexed = 2,
    Error = 3
}

/// <summary>
/// Доменный чекер IndexingState: единственный источник правила.
/// </summary>
public static class IndexingStateValidator
{
    public static Rule Validate(int value)
    {
        return Rule.CreateBuilder()
            .ErrorIf(nameof(IndexingState), !Enum.IsDefined(typeof(IndexingState), value),
                $"Неизвестное значение IndexingState: {value}. Допустимые: 0 (Pending), 1 (Indexing), 2 (Indexed), 3 (Error)")
            .Build();
    }
}