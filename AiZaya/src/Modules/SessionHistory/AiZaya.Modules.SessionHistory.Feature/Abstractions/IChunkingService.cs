using AiZaya.Modules.SessionHistory.Domain.Chunks;
using AiZaya.Modules.SessionHistory.Domain.Messages;

namespace AiZaya.Modules.SessionHistory.Feature.Abstractions;

/// <summary>
/// DTO для IChunkingService — данные из MessageCreatedDomainEvent,
/// без необходимости собирать Message aggregate.
/// </summary>
public sealed record ChunkingRequest(
    string MessageId,
    string SessionId,
    string Source,
    ChunkRole Role,
    MessageKind Kind,
    string Content,
    string? ToolCalls);

/// <summary>
/// IChunkingService — разбивает сообщение на чанки для векторного поиска.
/// Имплементация в Infrastructure слое.
/// </summary>
public interface IChunkingService
{
    /// <summary>
    /// Разбивает сообщение на фрагменты (чанки).
    /// Возвращает пустой список, если нечего чанковать (шум, пустое сообщение).
    /// </summary>
    IReadOnlyList<Chunk> ChunkMessage(ChunkingRequest request);
}