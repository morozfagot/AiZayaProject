using AiZaya.Shared.Domain.Abstractions;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Sessions;

/// <summary>
/// ActiveStatus — VO признака активности сессии (активна = текущая для Source).
/// Для одного Source может быть только одна активная сессия.
/// </summary>
public sealed partial class ActiveStatus : ValueObject
{
    public bool Value { get; private set; }

    private ActiveStatus()
    {
    }

    public static Rule Validate(bool value)
    {
        return Rule.CreateBuilder()
            .Build();
    }

    public static Result<ActiveStatus> Create(bool value)
    {
        var rule = Validate(value);
        if (rule.IsFailure)
            return rule.Error;

        return new ActiveStatus { Value = value };
    }

    protected override IEnumerable<object> GetComparisonValues()
    {
        yield return Value;
    }

    public override int GetHashCode() => Value.GetHashCode();

    public static explicit operator ActiveStatus(bool value) => Create(value).Value!;

    public override string ToString() => Value.ToString();
}

public partial class ActiveStatus : IEquatable<ActiveStatus>
{
    public bool Equals(ActiveStatus? other)
    {
        if (other is null) return false;
        return GetType() == other.GetType() && GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is ActiveStatus other && Equals(other);

    public static bool operator ==(ActiveStatus? left, ActiveStatus? right)
    {
        if (left is null && right is null) return true;
        if (left is null || right is null) return false;
        return left.Equals(right);
    }

    public static bool operator !=(ActiveStatus? left, ActiveStatus? right) => !(left == right);
}
