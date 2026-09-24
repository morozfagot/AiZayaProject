using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Chunks;

public static class ChunkErrors
{
    private const string Prefix = nameof(Chunk);

    public static Error NotFound(ChunkId chunkId) =>
        Error.NotFound(
            $"{Prefix}.{nameof(Error.NotFound)}",
            $"Чанк {chunkId} не найден");

    public static Error AlreadyIndexed(ChunkId chunkId, Dimension dimension) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyIndexed)}",
            $"Чанк {chunkId} уже проиндексирован в размерности {dimension.Value}");

    public static readonly Error InvalidDimension =
        Rule.CreateError(nameof(Dimension), "Dimension должен быть указан");

    public static readonly Error NoisyContent =
        Rule.CreateError(nameof(Chunk), "Content является шумом и не может быть проиндексирован");

    public static Error AlreadyIndexing(ChunkId chunkId) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyIndexing)}",
            $"Чанк {chunkId} уже индексируется");

    public static readonly Error ChunkingReturnedNoChunks =
        Error.Failure(
            $"{Prefix}.{nameof(ChunkingReturnedNoChunks)}",
            "Чанкинг не вернул ни одного чанка");
}
