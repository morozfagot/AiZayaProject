using AiZaya.Modules.SessionHistory.Domain.Chunks;
using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Messages.Events;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.Messaging;
using AiZaya.Shared.Feature.Validators;
using FluentValidation;
using MediatR;

namespace AiZaya.Modules.SessionHistory.Feature.Messages;

internal static class CheckIndexed
{
    public sealed record Command(
        string MessageId,
        int Dimension)
        : ICommand<Response>;

    public sealed record Response(bool AllIndexed);

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.MessageId).Validate(MessageId.Validate);
            RuleFor(x => x.Dimension).Validate(Dimension.Validate);
        }
    }

    internal sealed class Handler(
        IChunkRepository chunkRepository,
        IMessageRepository messageRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var messageId = MessageId.Create(request.MessageId).Value;
            var dimension = Dimension.Create(request.Dimension).Value;

            var message = await messageRepository.GetByIdAsync(messageId, cancellationToken);
            if (message is null) return MessageErrors.NotFound(messageId);

            var chunks = await chunkRepository.GetByMessageIdAsync(messageId, cancellationToken);
            if (chunks.Count == 0) return MessageErrors.ChunksNotFound(messageId);

            var allIndexed = chunks.All(c => c.IndexedDimensions.Contains(dimension));
            if (!allIndexed) return new Response(false);

            var result = message.MarkIndexed(dimension);
            if (result.IsFailure) return result.Error;
            
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new Response(true);
        }
    }

    /// <summary>
    /// MessageIndexedDomainEventHandler — в том же слайсе, где публикуется событие.
    /// Делегирует проверку сессии через MediatR в Sessions/CheckIndexed.
    /// </summary>
    internal sealed class MessageIndexedDomainEventHandler(
        ISender sender)
        : DomainEventHandler<MessageIndexedDomainEvent>
    {
        public override async Task Handle(MessageIndexedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            await sender.Send(new Sessions.CheckIndexed.Command(domainEvent.SessionId, domainEvent.Dimension), cancellationToken);
        }
    }
}