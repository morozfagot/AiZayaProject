using AiZaya.Shared.Domain.Abstractions.Interfaces;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Embedders;

public sealed partial class ModelName : IValueObject
{
    public const int MaxLength = 128;
    public const int MinLength = 1;

    public string Value { get; private set; } = null!;

    private ModelName()
    {
    }

    public static Rule Validate(string? value)
    {
        return Rule.CreateBuilder()
            .ErrorIf(nameof(ModelName), value is null || value.IsWhiteSpace(),
                "ModelName должен быть указан и не содержать пробелов")
            .ErrorIf(nameof(ModelName),
                value is not null && (value.Length < MinLength || value.Length > MaxLength),
                $"ModelName должен быть от {MinLength} до {MaxLength} символов")
            .Build();
    }

    public static Result<ModelName> Create(string? value)
    {
        var rule = Validate(value);

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        return new ModelName { Value = value! };
    }

    private IEnumerable<object> GetComparisonValues() => [Value];

    public static explicit operator ModelName(string value) => Create(value).Value!;

    public override string ToString() => Value;
}

public partial class ModelName : IEquatable<ModelName>
{
    public bool Equals(ModelName? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is ModelName other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(ModelName? left, ModelName? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(ModelName? left, ModelName? right) => !(left == right);
}