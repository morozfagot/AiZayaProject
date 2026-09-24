namespace AiZaya.Modules.SessionHistory.Domain.Embedders;

/// <summary>
/// IEmbedderRepository — репозиторий дубликатов эмбеддеров SessionHistory
/// (номинальное хранилище, TBD). Дубликат данных Embedders BC со статусами,
/// откуда берётся АКТИВНЫЙ эмбеддер (текущая размерность индексации).
/// </summary>
public interface IEmbedderRepository
{
    Task<Embedder?> FindByIdAsync(EmbedderId id, CancellationToken cancellationToken);

    Task<Embedder?> GetActiveAsync(CancellationToken cancellationToken); 

    void Add(Embedder embedder);

    void Update(Embedder embedder);
}
