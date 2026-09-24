using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Embedders;

public static class EmbedderErrors
{
    private const string Prefix = nameof(Embedder);

    public static Error NotFound(EmbedderId embedderId) =>
        Error.NotFound(
            $"{Prefix}.{nameof(Error.NotFound)}",
            $"Embedder {embedderId} не найден");

    public static readonly Error NoActiveEmbedder =
        Error.Conflict(
            $"{Prefix}.{nameof(NoActiveEmbedder)}",
            "Нет активного эмбеддера для индексации");

    public static readonly Error InvalidId =
        Rule.CreateError(nameof(EmbedderId), "EmbedderId должен быть указан");

    public static Error AlreadyExists(EmbedderId embedderId) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyExists)}",
            $"Embedder {embedderId} уже существует");
}
