using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Messages;

/// <summary>
/// ProcessingStatus — статус ИНФЕРЕНСА по сообщению (НЕ индексация и НЕ чанкинг).
/// Свойство <c>Message.ProcessingStatus</c> — nullable:
/// null = статус неприменим (сообщение типа AssistantResponse априори не обрабатывается).
/// Обрабатываться могут только UserMessage и AssistantMessage.
/// </summary>
public enum ProcessingStatus
{
    NotProcessed = 0,
    Processed = 1
}

/// <summary>
/// Доменный чекер ProcessingStatus: единственный источник правила.
/// </summary>
public static class ProcessingStatusValidator
{
    public static Rule Validate(int value)
    {
        return Rule.CreateBuilder()
            .ErrorIf(nameof(ProcessingStatus), !Enum.IsDefined(typeof(ProcessingStatus), value),
                $"Неизвестное значение ProcessingStatus: {value}. Допустимые: 0 (NotProcessed), 1 (Processed)")
            .Build();
    }
}