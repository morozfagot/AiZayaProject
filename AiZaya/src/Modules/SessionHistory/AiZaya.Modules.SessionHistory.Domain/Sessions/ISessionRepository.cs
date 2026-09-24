using AiZaya.Modules.SessionHistory.Domain.Messages;

namespace AiZaya.Modules.SessionHistory.Domain.Sessions;

/// <summary>
/// ISessionRepository — репозиторий сессий (номинальное хранилище, TBD).
/// </summary>
public interface ISessionRepository
{
    Task<Session?> GetByIdAsync(SessionId sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Session>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Session>> GetByStateAsync(IndexingState state, CancellationToken cancellationToken);

    void Add(Session session);

    void Update(Session session);

    /// <summary>
    /// Удаление сессии + всех её чанков (из Qdrant).
    /// </summary>
    Task DeleteBySessionIdAsync(SessionId sessionId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает все сессии без указанной размерности IndexedDimensions.
    /// </summary>
    Task<IReadOnlyList<Session>> GetNotIndexedDimensionAsync(Dimension indexedDimensions, CancellationToken cancellationToken);
}