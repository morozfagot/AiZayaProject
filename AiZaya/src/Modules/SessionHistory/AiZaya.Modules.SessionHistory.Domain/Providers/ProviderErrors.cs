using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Providers;

public static class ProviderErrors
{
    private const string Prefix = nameof(Provider);

    public static Error NotFound(ProviderId providerId) =>
        Error.NotFound(
            $"{Prefix}.{nameof(Error.NotFound)}",
            $"Provider {providerId} не найден");

    public static readonly Error InvalidId =
        Rule.CreateError(nameof(ProviderId), "ProviderId должен быть указан");

    public static Error AlreadyExists(ProviderId providerId) =>
        Error.Conflict(
            $"{Prefix}.{nameof(AlreadyExists)}",
            $"Provider {providerId} уже существует");

    public static Error Disabled(ProviderId providerId) =>
        Error.Failure(
            $"{Prefix}.{nameof(Disabled)}",
            $"Provider {providerId} отключён");
}
