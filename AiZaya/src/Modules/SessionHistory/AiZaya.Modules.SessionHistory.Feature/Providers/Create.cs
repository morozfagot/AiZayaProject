using AiZaya.Modules.Embedders.IntegrationEvents;
using AiZaya.Modules.SessionHistory.Domain.Providers;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.EventBus;
using AiZaya.Shared.Feature.Messaging;
using MediatR;

namespace AiZaya.Modules.SessionHistory.Feature.Providers;

/// <summary>
/// Use case: создание дубликата Provider из интеграционного события Embedders BC.
/// </summary>
internal static class Create
{
    public sealed record Command(
        Guid ProviderId,
        string ProviderType,
        string BaseUrl,
        string? ApiKey,
        int TimeoutMs,
        int? TokensPerMinute,
        int? RequestsPerMinute) : ICommand;

    internal sealed class Handler(
        IProviderRepository providerRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var providerId = ProviderId.Create(request.ProviderId).Value!;
            var existingProvider = await providerRepository.FindByIdAsync(providerId, cancellationToken);

            if (existingProvider is not null)
                return ProviderErrors.AlreadyExists(providerId);

            var type = ProviderType.Create(request.ProviderType).Value!;

            var baseUrl = BaseUrl.Create(request.BaseUrl).Value!;

            var apiKeyReference = ApiKeyReference.Create(request.ApiKey).Value!;

            var timeout = TimeoutMs.Create(request.TimeoutMs).Value!;
            
            var rateLimit = RateLimitPolicy.Create(
                request.TokensPerMinute,
                request.RequestsPerMinute).Value!;

            var providerResult = Provider.Create(
                providerId,
                type,
                baseUrl,
                apiKeyReference,
                timeout,
                rateLimit,
                DateTime.UtcNow);

            if (providerResult.IsFailure)
                return providerResult.Error;

            providerRepository.Add(providerResult.Value!);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }

    /// <summary>
    /// ProviderCreatedIntegrationEventHandler — делегирует к Create use case через MediatR.
    /// </summary>
    internal sealed class ProviderCreatedIntegrationEventHandler(
        ISender sender)
        : IntegrationEventHandler<ProviderCreatedIntegrationEvent>
    {
        public override async Task Handle(
            ProviderCreatedIntegrationEvent integrationEvent,
            CancellationToken cancellationToken = default)
        {
            await sender.Send(new Command(
                integrationEvent.ProviderId,
                integrationEvent.ProviderType,
                integrationEvent.BaseUrl,
                integrationEvent.ApiKey,
                integrationEvent.TimeoutMs,
                integrationEvent.TokensPerMinute,
                integrationEvent.RequestsPerMinute), cancellationToken);
        }
    }
}
