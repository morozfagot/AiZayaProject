using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Sessions;
using AiZaya.Modules.SessionHistory.Domain.Sessions.Events;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.Messaging;
using AiZaya.Shared.Feature.Validators;
using FluentValidation;
using MediatR;

namespace AiZaya.Modules.SessionHistory.Feature.Sessions;

internal static class CheckIndexed
{
    public sealed record Command(
        string SessionId,
        int Dimension)
        : ICommand<Response>;

    public sealed record Response(bool AllIndexed);

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.SessionId).Validate(SessionId.Validate);
            RuleFor(x => x.Dimension).Validate(Dimension.Validate);
        }
    }

    internal sealed class Handler(
        ISessionRepository sessionRepository,
        IMessageRepository messageRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var sessionId = SessionId.Create(request.SessionId).Value;
            var dimension = Dimension.Create(request.Dimension).Value;

            var session = await sessionRepository.GetByIdAsync(sessionId, cancellationToken);
            if (session is null) return SessionErrors.NotFound(sessionId);

            var messages = await messageRepository.GetBySessionIdAsync(sessionId, cancellationToken);
            if (messages.Count == 0) return SessionErrors.MessagesNotFound(sessionId);

            var allIndexed = messages.All(m => m.IndexedDimensions.Contains(dimension));
            if (!allIndexed) return new Response(false);

            var result = session.MarkIndexed(dimension);
            if (result.IsFailure) return result.Error;

            sessionRepository.Update(session);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new Response(true);
        }
    }

    /// <summary>
    /// SessionIndexedDomainEventHandler — в том же слайсе, где публикуется событие.
    /// Делегирует проверку всех сессий через MediatR в Sessions/CheckAllIndexed.
    /// </summary>
    internal sealed class SessionIndexedDomainEventHandler(
        ISender sender)
        : DomainEventHandler<SessionIndexedDomainEvent>
    {
        public override async Task Handle(SessionIndexedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            await sender.Send(new CheckAllIndexed.Command(domainEvent.Dimension), cancellationToken);
        }
    }
}