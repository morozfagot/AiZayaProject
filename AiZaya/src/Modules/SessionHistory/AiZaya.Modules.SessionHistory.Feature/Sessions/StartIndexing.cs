using AiZaya.Modules.SessionHistory.Domain.Chunks;
using AiZaya.Modules.SessionHistory.Domain.Embedders;
using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Sessions;
using AiZaya.Modules.SessionHistory.Domain.Sessions.Events;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.Endpoints;
using AiZaya.Shared.Feature.Messaging;
using AiZaya.Shared.Feature.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AiZaya.Modules.SessionHistory.Feature.Sessions;

internal static class StartIndexing
{
    public sealed record Command : ICommand<Response>;

    public sealed record Response(int SessionsCount);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder endpoint)
        {
            endpoint.Post<Response>(
                "/sessions/start-indexing",
                "Начать индексацию всех сессий",
                "Запускает индексацию всех неиндексированных чанков во всех сессиях",
                [Tags.Sessions],
                async (ISender sender) =>
                {
                    var result = await sender.Send(new Command());
                    return result.Match(
                        response => TypedResults.Ok(response),
                        ApiResults.Problem);
                });
        }
    }

    internal sealed class Handler(
        IEmbedderRepository embedderRepository,
        ISessionRepository sessionRepository,
        IMessageRepository messageRepository,
        IChunkRepository chunkRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            // Получаем активный эмбеддер и его размерность
            var activeEmbedder = await embedderRepository.GetActiveAsync(cancellationToken);
            if (activeEmbedder is null)
                return EmbedderErrors.NoActiveEmbedder;

            var dimension = Dimension.Create(activeEmbedder.Dimension.Value).Value;

            // Получаем все сессии без текущей размерности IndexedDimensions
            var sessions = await sessionRepository.GetNotIndexedDimensionAsync(dimension, cancellationToken);
            if (sessions.Count == 0) return new Response(0);

            foreach (var session in sessions.Where(s => s.IndexingState != IndexingState.Indexing && !s.IndexedDimensions.Contains(dimension)))
            {
                var result = session.MarkIndexing();
                if (result.IsFailure) return result.Error;
                sessionRepository.Update(session);
            }

            // Отмечаем все непроиндексированные сообщения как indexing.
            var messages = await messageRepository.GetNotIndexedDimensionAsync(dimension, cancellationToken);
            foreach (var message in messages.Where(m => m.IndexingState != IndexingState.Indexing && !m.IndexedDimensions.Contains(dimension)))
            {
                var msgResult = message.MarkIndexing();
                if (msgResult.IsFailure) return msgResult.Error;
            }

            // Отмечаем все непроиндексированные чанки как indexing
            var chunks = await chunkRepository.GetNotIndexedDimensionAsync(dimension, cancellationToken);
            foreach (var chunk in chunks.Where(c => c.IndexingState != IndexingState.Indexing && !c.IndexedDimensions.Contains(dimension)))
            {
                var chunkResult = chunk.MarkIndexing();
                if (chunkResult.IsFailure) return chunkResult.Error;
                chunkRepository.Update(chunk);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new Response(sessions.Count);
        }
    }

    /// <summary>
    /// SessionIndexingStartedDomainEventHandler — в том же слайсе, где публикуется событие.
    /// Делегирует индексацию через MediatR в Chunks/IndexAll use case.
    /// </summary>
    internal sealed class SessionIndexingStartedDomainEventHandler(
        ISender sender)
        : DomainEventHandler<SessionIndexingStartedDomainEvent>
    {
        public override async Task Handle(SessionIndexingStartedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            await sender.Send(new Chunks.IndexAll.Command(), cancellationToken);
        }
    }
}
