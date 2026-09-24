using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Sessions.Events;
using AiZaya.Shared.Domain.Abstractions;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Sessions;

/// <summary>
/// Session — агрегат состояния сессии (Pending/Indexing/Indexed/Error).
/// Пересчитывается из сообщений. Привязана к рабочей области (WorkspacePath).
/// </summary>
public sealed partial class Session : AggregateRoot<SessionId>
{
    public WorkspacePath WorkspacePath { get; private set; } = null!;
    public IndexingState IndexingState { get; private set; }
    public ActiveStatus IsActive { get; private set; } = null!;
    public IReadOnlyList<Dimension> IndexedDimensions { get; private set; } = [];
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Session()
    {
    }

    public static Result<Session> Create(
        SessionId id,
        WorkspacePath workspacePath)
    {
        var rule = Rule.CreateBuilder()
            .ErrorIf(nameof(SessionId), id is null || string.IsNullOrWhiteSpace(id.Value), "SessionId не может быть пустым")
            .ErrorIf(nameof(WorkspacePath), workspacePath is null || string.IsNullOrWhiteSpace(workspacePath.Value), "WorkspacePath не может быть пустым")
            .Build();

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        var now = DateTime.UtcNow;

        var session = new Session
        {
            Id = id!,
            WorkspacePath = workspacePath!,
            IndexingState = IndexingState.Pending,
            IsActive = ActiveStatus.Create(true).Value!,
            IndexedDimensions = [],
            CreatedAt = now,
            UpdatedAt = now
        };

        return session;
    }

    /// <summary>
    /// Деактивация сессии.
    /// </summary>
    public Result Deactivate()
    {
        if (!IsActive.Value)
            return Result.Success(); //тут ошибка наоборот - сессия уже неактивна

        IsActive = ActiveStatus.Create(false).Value!;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Активация сессии.
    /// </summary>
    public Result Activate(DateTime nowUtc)
    {
        if (IsActive.Value)
            return Result.Success(); // а тут ошибка - сессия уже активна

        IsActive = ActiveStatus.Create(true).Value!;
        UpdatedAt = nowUtc;

        return Result.Success();
    }

    /// <summary>
    /// Устанавливает сессию в состояние индексации. Возвращает ошибку, если уже индексируется.
    /// </summary>
    public Result MarkIndexing()
    {
        if (IndexingState == IndexingState.Indexing)
        {
            return SessionErrors.AlreadyIndexing(Id);
        }

        IndexingState = IndexingState.Indexing;
        UpdatedAt = DateTime.UtcNow;

        Raise(new SessionIndexingStartedDomainEvent(Id.Value, UpdatedAt));

        return Result.Success();
    }

    public Result MarkIndexed(Dimension dimension)
    {
        if (dimension is null)
        {
            return SessionErrors.InvalidDimension;
        }

        if (IndexedDimensions.Contains(dimension))
        {
            return SessionErrors.AlreadyIndexed(Id, dimension);
        }

        IndexedDimensions = IndexedDimensions.Append(dimension).ToArray();
        IndexingState = IndexingState.Indexed;
        UpdatedAt = DateTime.UtcNow;

        Raise(new SessionIndexedDomainEvent(Id.Value, dimension.Value, UpdatedAt));

        return Result.Success();
    }

    public Result MarkPending()
    {
        if (IndexingState == IndexingState.Pending)
        {
            return Result.Success();
        }

        IndexingState = IndexingState.Pending;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result MarkError()
    {
        IndexingState = IndexingState.Error;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result ClearIndex(Dimension dimension)
    {
        if (dimension is null)
        {
            return SessionErrors.InvalidDimension;
        }

        if (!IndexedDimensions.Contains(dimension))
        {
            return Result.Success();
        }

        IndexedDimensions = IndexedDimensions.Where(d => d != dimension).ToArray();
        IndexingState = IndexingState.Pending;
        UpdatedAt = DateTime.UtcNow;

        Raise(new SessionIndexClearedDomainEvent(Id.Value, dimension.Value, UpdatedAt));

        return Result.Success();
    }

    private IEnumerable<object> GetComparisonValues() => [Id];
}

public partial class Session : IEquatable<Session>
{
    public bool Equals(Session? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is Session other && Equals(other);

    public override int GetHashCode() => Id.GetHashCode();

    public static bool operator ==(Session? left, Session? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(Session? left, Session? right) => !(left == right);
}