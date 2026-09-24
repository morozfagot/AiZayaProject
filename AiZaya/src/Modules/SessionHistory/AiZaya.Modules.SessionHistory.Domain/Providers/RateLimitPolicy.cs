using AiZaya.Shared.Domain.Abstractions.Interfaces;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Providers;

/// <summary>
/// RateLimitPolicy — лимиты запросов провайдера (nullable поля: лимит может не задаваться).
/// Нужен для обращения к API эмбеддера (EmbedderProviderConfig.TokensPerMinute/RequestsPerMinute).
/// </summary>
public sealed partial class RateLimitPolicy : IValueObject
{
    public const int MaxValue = 10_000_000;
    public const int MinValue = 0;

    public int? TokensPerMinute { get; private set; }

    public int? RequestsPerMinute { get; private set; }

    private RateLimitPolicy()
    {
    }

    public static Result<RateLimitPolicy> Create(int? tokensPerMinute, int? requestsPerMinute)
    {
        var rule = Rule.CreateBuilder()
            .ErrorIf(nameof(RateLimitPolicy), tokensPerMinute < MinValue || tokensPerMinute > MaxValue,
                $"TokensPerMinute должен быть от {MinValue} до {MaxValue}")
            .ErrorIf(nameof(RateLimitPolicy), requestsPerMinute < MinValue || requestsPerMinute > MaxValue,
                $"RequestsPerMinute должен быть от {MinValue} до {MaxValue}")
            .Build();

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        return new RateLimitPolicy
        {
            TokensPerMinute = tokensPerMinute,
            RequestsPerMinute = requestsPerMinute
        };
    }

    private IEnumerable<object> GetComparisonValues() => [TokensPerMinute, RequestsPerMinute];
}

public partial class RateLimitPolicy : IEquatable<RateLimitPolicy>
{
    public bool Equals(RateLimitPolicy? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is RateLimitPolicy other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var component in GetComparisonValues())
        {
            hash.Add(component?.GetHashCode() ?? 0);
        }
        return hash.ToHashCode();
    }

    public static bool operator ==(RateLimitPolicy? left, RateLimitPolicy? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(RateLimitPolicy? left, RateLimitPolicy? right) => !(left == right);
}
