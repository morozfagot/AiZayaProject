using AiZaya.Modules.SessionHistory.Domain.Embedders.Events;
using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Providers;
using AiZaya.Shared.Domain.Abstractions;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Embedders;

/// <summary>
/// Embedder — дубликат данных об эмбеддере из Embedders BC.
/// Завязан на провайдере (ProviderId): данные провайдера нужны для обращения к API эмбеддера.
/// Хранит модель, размерность и признак активности. Активный эмбеддер = текущий:
/// размерность для индексации берётся именно из него (статус по текущему эмбеддеру).
/// </summary>
public sealed partial class Embedder : AggregateRoot<EmbedderId>
{
    public ProviderId ProviderId { get; private set; } = null!;

    public ModelName ModelName { get; private set; } = null!;

    public Dimension Dimension { get; private set; } = null!;

    public ActiveStatus IsActive { get; private set; } = null!;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? SwitchedAtUtc { get; private set; }

    private Embedder()
    {
    }

    public static Result<Embedder> Create(
        EmbedderId id,
        ProviderId providerId,
        ModelName modelName,
        Dimension dimension,
        DateTime nowUtc)
    {
        var rule = Rule.CreateBuilder()
            .ErrorIf(nameof(EmbedderId), id is null || id.Value == Guid.Empty, "EmbedderId не может быть пустым")
            .ErrorIf(nameof(ProviderId), providerId is null || providerId.Value == Guid.Empty, "ProviderId не может быть пустым")
            .ErrorIf(nameof(ModelName), modelName is null, "ModelName должен быть указан")
            .ErrorIf(nameof(Dimension), dimension is null, "Dimension должна быть указана")
            .Build();

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        var embedder = new Embedder
        {
            Id = id!,
            ProviderId = providerId!,
            ModelName = modelName!,
            Dimension = dimension!,
            IsActive = ActiveStatus.Create(false).Value!,
            CreatedAtUtc = nowUtc
        };

        return embedder;
    }

    /// <summary>
    /// Активация эмбеддера (смена активной модели/размерности).
    /// Публикует <see cref="EmbedderActivatedDomainEvent"/> — триггер проверки индексации
    /// сообщений в новой размерности. Деактивация старой модели события НЕ публикует:
    /// проверка нужна только по факту включения.
    /// </summary>
    public Result Activate(DateTime nowUtc)
    {
        if (IsActive.Value)
        {
            return Result.Success();
        }

        IsActive = ActiveStatus.Create(true).Value!;
        SwitchedAtUtc = nowUtc;

        Raise(new EmbedderActivatedDomainEvent(
            Id.Value,
            ProviderId.Value,
            ModelName.Value,
            Dimension.Value,
            nowUtc));

        return Result.Success();
    }

    public Result Deactivate(DateTime nowUtc)
    {
        if (!IsActive.Value)
        {
            return Result.Success();
        }

        IsActive = ActiveStatus.Create(false).Value!;
        SwitchedAtUtc = nowUtc;

        return Result.Success();
    }

    private IEnumerable<object> GetComparisonValues() => [Id];
}

public partial class Embedder : IEquatable<Embedder>
{
    public bool Equals(Embedder? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is Embedder other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var component in GetComparisonValues())
        {
            hash.Add(component.GetHashCode());
        }
        return hash.ToHashCode();
    }

    public static bool operator ==(Embedder? left, Embedder? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(Embedder? left, Embedder? right) => !(left == right);
}
