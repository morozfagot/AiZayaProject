using AiZaya.Modules.SessionHistory.Domain.Messages.Events;
using AiZaya.Modules.SessionHistory.Domain.Sessions;
using AiZaya.Shared.Domain.Abstractions;
using AiZaya.Shared.Domain.Results;
using System.Text.Json;

namespace AiZaya.Modules.SessionHistory.Domain.Messages;

/// <summary>
/// Message — номинальное сообщение в истории сессии.
/// Append-only: после создания не изменяется. Хранит полный текст + метаданные + роли.
/// Вектор эмбеддинга НЕ хранится (он transient, передаётся в Qdrant-хранилище).
/// </summary>
public sealed partial class Message : AggregateRoot<MessageId>
{
    public SessionId SessionId { get; private set; } = null!;

    public Source Source { get; private set; } = null!;

    public MessageRole Role { get; private set; }

    public MessageKind Kind { get; private set; }

    public Content Content { get; private set; } = null!;

    public Timestamp Timestamp { get; private set; } = null!;

    public Mode? Mode { get; private set; }

    public IReadOnlyList<ToolCall> ToolCalls { get; private set; } = [];

    public ParentMessageId? ParentMessageId { get; private set; }

    public IReadOnlyList<Dimension> IndexedDimensions { get; private set; } = [];

    public IndexingState IndexingState { get; private set; }

    public ProcessingStatus? Processed { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private Message()
    {
    }

    public static Result<Message> Create(
        MessageId id,
        SessionId sessionId,
        Source source,
        MessageRole role,
        MessageKind kind,
        Content content,
        Timestamp timestamp,
        Mode? mode,
        IReadOnlyList<ToolCall>? toolCalls,
        ParentMessageId? parentMessageId)
    {
        var rule = Rule.CreateBuilder()
            .ErrorIf(nameof(MessageId), id is null || string.IsNullOrWhiteSpace(id.Value), "MessageId не может быть пустым")
            .ErrorIf(nameof(SessionId), sessionId is null || string.IsNullOrWhiteSpace(sessionId.Value), "SessionId не может быть пустым")
            .ErrorIf(nameof(Source), source is null || string.IsNullOrWhiteSpace(source.Value), "Source должен быть валидным")
            .ErrorIf(nameof(MessageRole), !Enum.IsDefined(typeof(MessageRole), (int)role), "MessageRole должен быть валидным")
            .ErrorIf(nameof(MessageKind), !Enum.IsDefined(typeof(MessageKind), (int)kind), "MessageKind должен быть валидным")
            .ErrorIf(nameof(Content), content is null || string.IsNullOrWhiteSpace(content.Value), "Content не может быть пустым")
            .ErrorIf(nameof(Timestamp), timestamp is null, "Timestamp должен быть указан")
            .ErrorIf(nameof(MessageKind), kind == MessageKind.ToolUse && role != MessageRole.AssistantMessage,
                "MessageKind.ToolUse допустим только при роли AssistantMessage")
            .ErrorIf(nameof(MessageKind), kind == MessageKind.ToolResult && role != MessageRole.AssistantResponse,
                "MessageKind.ToolResult допустим только при роли AssistantResponse")
            .Build();

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        ProcessingStatus? initialProcessed = role == MessageRole.AssistantResponse
            ? null
            : ProcessingStatus.NotProcessed;

        var message = new Message
        {
            Id = id!,
            SessionId = sessionId!,
            Source = source!,
            Role = role,
            Kind = kind,
            Content = content!,
            Timestamp = timestamp!,
            Mode = mode,
            ToolCalls = toolCalls ?? [],
            ParentMessageId = parentMessageId,
            IndexedDimensions = [],
            IndexingState = IndexingState.Pending,
            Processed = initialProcessed,
            CreatedAt = DateTime.UtcNow
        };

        var toolCallsJson = message.ToolCalls.Count > 0
            ? JsonSerializer.Serialize(message.ToolCalls.Select(tc => new { tc.ToolName, tc.Arguments }))
            : null;

        message.Raise(new MessageCreatedDomainEvent(
            message.Id.Value,
            message.SessionId.Value,
            message.Source.Value,
            (int)message.Role,
            (int)message.Kind,
            message.Content.Value,
            toolCallsJson,
            ComputeContentHash(message.Content.Value),
            message.Timestamp.Value,
            message.Mode?.Value,
            message.ParentMessageId?.Value.Value));

        return message;
    }

    /// <summary>
    /// Регистрирует индексацию в размерности. Передаваемая размерность и есть ТЕКУЩАЯ
    /// (индексация всегда выполняется в размерности активного эмбеддера) → статус Indexed.
    /// </summary>
    public Result MarkIndexed(Dimension dimension)
    {
        if (dimension is null)
        {
            return MessageErrors.InvalidDimension;
        }

        if (IndexedDimensions.Contains(dimension))
        {
            return MessageErrors.AlreadyIndexed(Id, dimension);
        }

        IndexedDimensions = IndexedDimensions.Append(dimension).ToArray();
        IndexingState = IndexingState.Indexed;

        Raise(new MessageIndexedDomainEvent(Id.Value, SessionId.Value, dimension.Value, DateTime.UtcNow));

        return Result.Success();
    }

    /// <summary>
    /// Очистка индекса сообщения в размерности: удаляет размерность из проиндексированных,
    /// статус в Pending и публикует <see cref="MessageIndexClearedDomainEvent"/>.
    /// </summary>
    public Result ClearIndexedDimension(Dimension dimension)
    {
        if (dimension is null)
        {
            return MessageErrors.InvalidDimension;
        }

        if (!IndexedDimensions.Contains(dimension))
        {
            return Result.Success();
        }

        IndexedDimensions = IndexedDimensions.Where(d => d != dimension).ToArray();
        IndexingState = IndexingState.Pending;

        Raise(new MessageIndexClearedDomainEvent(Id.Value, SessionId.Value, dimension.Value, DateTime.UtcNow));

        return Result.Success();
    }

    /// <summary>
    /// Устанавливает сообщение в состояние индексации. Возвращает ошибку, если уже индексируется.
    /// </summary>
    public Result MarkIndexing()
    {
        if (IndexingState == IndexingState.Indexing)
        {
            return MessageErrors.AlreadyIndexing(Id);
        }

        IndexingState = IndexingState.Indexing;
        return Result.Success();
    }

    public void MarkError() => IndexingState = IndexingState.Error;

    /// <summary>
    /// Отмечает сообщение как обработанное (инференс выполнен).
    /// AssistantResponse априори не обрабатывается — статус для него неприменим.
    /// </summary>
    public Result MarkProcessed()
    {
        if (Role == MessageRole.AssistantResponse)
        {
            return MessageErrors.CannotProcess(Id);
        }

        Processed = ProcessingStatus.Processed;
        return Result.Success();
    }

    private static string ComputeContentHash(string content)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes);
    }

    private IEnumerable<object> GetComparisonValues() => [Id];
}

public partial class Message : IEquatable<Message>
{
    public bool Equals(Message? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is Message other && Equals(other);

    public override int GetHashCode() => Id.GetHashCode();

    public static bool operator ==(Message? left, Message? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(Message? left, Message? right) => !(left == right);
}