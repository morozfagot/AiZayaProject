using AiZaya.Shared.Domain.Abstractions.Interfaces;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Embedders;

/// <summary>
/// ActiveStatus — VO признака активности (эмбеддер/провайдер активен = текущий).
/// </summary>
public sealed partial class ActiveStatus : IValueObject
{
    public bool Value { get; private set; }

    private ActiveStatus()
    {
    }

    public static Result<ActiveStatus> Create(bool value)
    {
        return new ActiveStatus { Value = value };
    }

    private IEnumerable<object> GetComparisonValues() => [Value];

    public static explicit operator ActiveStatus(bool value) => Create(value).Value!;

    public override string ToString() => Value.ToString();
}

public partial class ActiveStatus : IEquatable<ActiveStatus>
{
    public bool Equals(ActiveStatus? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is ActiveStatus other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(ActiveStatus? left, ActiveStatus? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(ActiveStatus? left, ActiveStatus? right) => !(left == right);
}