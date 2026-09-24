using AiZaya.Shared.Domain.Abstractions.Interfaces;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Providers;

public sealed partial class ProviderId : IValueObject
{
    private ProviderId()
    {
    }

    public Guid Value { get; private set; }

    public static Rule Validate(Guid value)
    {
        return Rule.CreateBuilder()
            .ErrorIf(nameof(ProviderId), value == Guid.Empty, "ProviderId не может быть пустым Guid")
            .Build();
    }

    public static Result<ProviderId> Create()
    {
        var value = Guid.CreateVersion7();
        return new ProviderId { Value = value };
    }

    public static Result<ProviderId> Create(Guid value)
    {
        var rule = Validate(value);
        if (rule.IsFailure)
            return rule.Error;

        return new ProviderId { Value = value };
    }

    private IEnumerable<object> GetComparisonValues() => [Value];

    public static explicit operator ProviderId(Guid value) => Create(value).Value!;

    public override string ToString() => Value.ToString();
}

public partial class ProviderId : IEquatable<ProviderId>
{
    public bool Equals(ProviderId? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is ProviderId other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(ProviderId? left, ProviderId? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(ProviderId? left, ProviderId? right) => !(left == right);
}
