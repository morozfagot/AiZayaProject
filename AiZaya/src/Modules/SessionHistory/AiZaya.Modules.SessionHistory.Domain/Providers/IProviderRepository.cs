namespace AiZaya.Modules.SessionHistory.Domain.Providers;

/// <summary>
/// IProviderRepository — репозиторий дубликатов провайдеров SessionHistory
/// (номинальное хранилище, TBD). Дубликат данных Embedders BC: данные нужны
/// для обращения к API эмбеддера (формирование EmbedderProviderConfig).
/// </summary>
public interface IProviderRepository
{
    Task<Provider?> FindByIdAsync(ProviderId id, CancellationToken cancellationToken);

    Task<Provider?> GetActiveAsync(CancellationToken cancellationToken);

    void Add(Provider provider);

    void Update(Provider provider);
}