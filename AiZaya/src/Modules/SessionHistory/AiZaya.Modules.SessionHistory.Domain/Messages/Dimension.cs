using AiZaya.Shared.Domain.Abstractions.Interfaces;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Messages;

/// <summary>
/// Dimension — размерность вектора эмбеддинга (VO, НЕ int).
/// Используется в Message.IndexedDimensions и Chunk.Dimension.
/// </summary>
public sealed partial class Dimension : IValueObject
{
    public const int MinValue = 1;

    public int Value { get; private set; }

    private Dimension()
    {
    }

    public static Rule Validate(int value)
    {
        return Rule.CreateBuilder()
            .ErrorIf(nameof(Dimension), value < MinValue,
                $"Dimension должен быть ≥ {MinValue}")
            .Build();
    }

    public static Result<Dimension> Create(int value)
    {
        var rule = Validate(value);

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        return new Dimension { Value = value };
    }

    private IEnumerable<object> GetComparisonValues() => [Value];

    public static explicit operator Dimension(int value) => Create(value).Value!;

    public override string ToString() => Value.ToString();
}

public partial class Dimension : IEquatable<Dimension>
{
    public bool Equals(Dimension? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj)
    {
        return obj is Dimension other && Equals(other);
    }

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(Dimension? left, Dimension? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(Dimension? left, Dimension? right) => !(left == right);
}