using AiZaya.Shared.Domain.Abstractions.Interfaces;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Providers;

/// <summary>
/// ApiKeyReference — API-ключ провайдера (nullable: Ollama не требует ключа).
/// Нужен для обращения к API эмбеддера (EmbedderProviderConfig.ApiKey).
/// </summary>
public sealed partial class ApiKeyReference : IValueObject
{
    public string? Value { get; private set; }

    private ApiKeyReference()
    {
    }

    public static Rule Validate(string? value)
    {
        return Rule.CreateBuilder()
            .ErrorIf(nameof(ApiKeyReference), value is not null && value.IsWhiteSpace(),
                "ApiKeyReference не должен содержать пробелов")
            .Build();
    }

    public static Result<ApiKeyReference> Create(string? value)
    {
        var rule = Validate(value);

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        return new ApiKeyReference { Value = value };
    }

    private IEnumerable<object> GetComparisonValues() => [Value];

    public static explicit operator ApiKeyReference(string? value) => Create(value).Value!;

    public override string ToString() => Value ?? string.Empty;
}

public partial class ApiKeyReference : IEquatable<ApiKeyReference>
{
    public bool Equals(ApiKeyReference? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is ApiKeyReference other && Equals(other);

    public override int GetHashCode() => Value?.GetHashCode() ?? 0;

    public static bool operator ==(ApiKeyReference? left, ApiKeyReference? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(ApiKeyReference? left, ApiKeyReference? right) => !(left == right);
}
