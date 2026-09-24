using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Sessions;
using AiZaya.Modules.SessionHistory.IntegrationEvents.Sessions;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.EventBus;
using AiZaya.Shared.Feature.Messaging;
using AiZaya.Shared.Feature.Validators;
using FluentValidation;
using MediatR;

namespace AiZaya.Modules.SessionHistory.Feature.Sessions;

/// <summary>
/// Use case: проверка всех сессий источника — все ли проиндексированы в размерности.
/// Если да — публикует SessionsIndexedIntegrationEvent.
/// </summary>
internal static class CheckAllIndexed
{
    public sealed record Command(int Dimension) : ICommand<Response>;

    public sealed record Response(bool AllIndexed);

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Dimension).Validate(Dimension.Validate);
        }
    }

    internal sealed class Handler(
        ISessionRepository sessionRepository,
        IEventBus eventBus)
        : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var dimension = Dimension.Create(request.Dimension).Value;

            var sessions = await sessionRepository.GetAllAsync(cancellationToken);
            if (sessions.Count == 0) return new Response(true);

            var allIndexed = sessions.All(s => s.IndexedDimensions.Contains(dimension));
            if (!allIndexed) return new Response(false);

            var integrationEvent = new SessionsIndexedIntegrationEvent();

            await eventBus.PublishAsync(integrationEvent, cancellationToken);
            
            return new Response(true);
        }
    }
}