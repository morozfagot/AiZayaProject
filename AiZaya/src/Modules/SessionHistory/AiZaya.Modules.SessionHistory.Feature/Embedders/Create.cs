using AiZaya.Modules.Embedders.IntegrationEvents;
using AiZaya.Modules.SessionHistory.Domain.Embedders;
using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Providers;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.EventBus;
using AiZaya.Shared.Feature.Messaging;
using MediatR;

namespace AiZaya.Modules.SessionHistory.Feature.Embedders;

/// <summary>
/// Use case: создание дубликата Embedder из интеграционного события Embedders BC.
/// </summary>
internal static class Create
{
    public sealed record Command(
        Guid EmbedderId,
        Guid ProviderId,
        string ModelName,
        int Dimension) : ICommand;

    internal sealed class Handler(
        IEmbedderRepository embedderRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            // VO валидируются RulePipelineBehavior до входа в Handler.
            var embedderId = EmbedderId.Create(request.EmbedderId).Value!;
            var providerId = ProviderId.Create(request.ProviderId).Value!;
            var dimension = Dimension.Create(request.Dimension).Value!;
            var modelName = ModelName.Create(request.ModelName).Value!;

            var existingEmbedder = await embedderRepository.FindByIdAsync(embedderId, cancellationToken);
            if (existingEmbedder is not null) return EmbedderErrors.AlreadyExists(embedderId);

            var embedderResult = Embedder.Create(embedderId, providerId, modelName, dimension, DateTime.UtcNow);
            if (embedderResult.IsFailure) return embedderResult.Error;

            embedderRepository.Add(embedderResult.Value!);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }

    /// <summary>
    /// EmbedderCreatedIntegrationEventHandler — делегирует к Create use case через MediatR.
    /// </summary>
    internal sealed class EmbedderCreatedIntegrationEventHandler(
        ISender sender)
        : IntegrationEventHandler<EmbedderCreatedIntegrationEvent>
    {
        public override async Task Handle(EmbedderCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        {
            await sender.Send(new Command(
                integrationEvent.EmbedderId,
                integrationEvent.ProviderId,
                integrationEvent.ModelName,
                integrationEvent.Dimension), cancellationToken);
        }
    }
}
