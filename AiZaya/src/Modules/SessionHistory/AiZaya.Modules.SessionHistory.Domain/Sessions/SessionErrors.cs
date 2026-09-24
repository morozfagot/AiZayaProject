using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Sessions;

public static class SessionErrors
{
    private const string Prefix = nameof(Session);

    public static Error NotFound(SessionId sessionId) =>
        Error.NotFound(
            $"{Prefix}.{nameof(Error.NotFound)}",
            $"Сессия {sessionId} не найдена");

    public static readonly Error InvalidWorkspacePath =
        Rule.CreateError(nameof(WorkspacePath), "WorkspacePath должен быть указан");

    public static readonly Error InvalidDimension =
        Rule.CreateError(nameof(Dimension), "Dimension должен быть указан");

    public static Error AlreadyIndexed(SessionId sessionId, Dimension dimension) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyIndexed)}",
            $"Сессия {sessionId} уже проиндексирована в размерности {dimension.Value}");

    public static Error MessagesNotFound(SessionId sessionId) =>
        Error.NotFound(
            $"{Prefix}.{nameof(MessagesNotFound)}",
            $"Сообщения для сессии {sessionId} не найдены");

    public static Error AlreadyIndexing(SessionId sessionId) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyIndexing)}",
            $"Сессия {sessionId} уже индексируется");
}
