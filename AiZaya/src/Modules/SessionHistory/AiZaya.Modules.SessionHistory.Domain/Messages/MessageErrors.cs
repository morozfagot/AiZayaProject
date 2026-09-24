using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Messages;

public static class MessageErrors
{
    private const string Prefix = nameof(Message);

    public static Error NotFound(MessageId messageId) =>
        Error.NotFound(
            $"{Prefix}.{nameof(Error.NotFound)}",
            $"Сообщение {messageId} не найдено");

    public static Error AlreadyIndexed(MessageId messageId, Dimension dimension) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyIndexed)}",
            $"Сообщение {messageId} уже проиндексировано в размерности {dimension.Value}");

    public static Error CannotProcess(MessageId messageId) =>
        Error.Failure(
            $"{Prefix}.{nameof(CannotProcess)}",
            $"Сообщение {messageId} (AssistantResponse) априори не может быть обработано (инференс неприменим)");

    public static readonly Error InvalidDimension =
        Rule.CreateError(nameof(Dimension), "Dimension должен быть указан");

    public static Error AlreadyIndexing(MessageId messageId) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyIndexing)}",
            $"Сообщение {messageId} уже индексируется");

    public static Error ChunksNotFound(MessageId messageId) =>
        Error.NotFound(
            $"{Prefix}.{nameof(ChunksNotFound)}",
            $"Чанки для сообщения {messageId} не найдены");
}