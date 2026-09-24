using AiZaya.Modules.Embedders.IntegrationEvents;
using AiZaya.Modules.SessionHistory.Domain.Embedders;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.EventBus;
using AiZaya.Shared.Feature.Messaging;
using MediatR;

namespace AiZaya.Modules.SessionHistory.Feature.Embedders;

/// <summary>
/// Use case: активация эмбеддера из интеграционного события Embedders BC.
/// </summary>
internal static class Activate
{
    public sealed record Command(
        Guid EmbedderId,
        DateTime ActivatedAt) : ICommand;

    internal sealed class Handler(
        IEmbedderRepository embedderRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var embedderId = EmbedderId.Create(request.EmbedderId).Value!;
            var embedder = await embedderRepository.FindByIdAsync(embedderId, cancellationToken);
            if (embedder is null) return EmbedderErrors.NotFound(embedderId);

            var result = embedder.Activate(request.ActivatedAt);
            if (result.IsFailure) return result.Error;

            embedderRepository.Update(embedder);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }

    /// <summary>
    /// EmbedderActivatedIntegrationEventHandler — делегирует к Activate use case через MediatR.
    /// </summary>
    internal sealed class EmbedderActivatedIntegrationEventHandler(
        ISender sender)
        : IntegrationEventHandler<EmbedderActivatedIntegrationEvent>
    {
        public override async Task Handle(EmbedderActivatedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        {
            await sender.Send(new Command(
                integrationEvent.EmbedderId,
                integrationEvent.OccurredOnUtc), cancellationToken);
        }
    }
}
