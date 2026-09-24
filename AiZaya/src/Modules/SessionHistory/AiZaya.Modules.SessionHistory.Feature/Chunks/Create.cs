using AiZaya.Modules.SessionHistory.Domain.Chunks;
using AiZaya.Modules.SessionHistory.Domain.Chunks.Events;
using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Sessions;
using AiZaya.Modules.SessionHistory.Feature.Abstractions;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.Messaging;
using AiZaya.Shared.Feature.Validators;
using FluentValidation;
using MediatR;

namespace AiZaya.Modules.SessionHistory.Feature.Chunks;

internal static class Create
{
    public sealed record Command(
        string MessageId,
        string SessionId,
        string Source,
        int Role,
        int Kind,
        string Content,
        string? ToolCalls)
        : ICommand<Response>;

    public sealed record Response(int ChunksCreated);

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.MessageId).Validate(MessageId.Validate);
            RuleFor(x => x.SessionId).Validate(SessionId.Validate);
            RuleFor(x => x.Source).Validate(Source.Validate);
            RuleFor(x => x.Role).Validate(ChunkRoleValidator.Validate);
            RuleFor(x => x.Kind).Validate(MessageKindValidator.Validate);
            RuleFor(x => x.Content).Validate(Content.Validate);
        }
    }

    internal sealed class Handler(
        IChunkingService chunkingService,
        IChunkRepository chunkRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var chunkingRequest = new ChunkingRequest(
                request.MessageId,
                request.SessionId,
                request.Source,
                (ChunkRole)request.Role,
                (MessageKind)request.Kind,
                request.Content,
                request.ToolCalls);

            var chunks = chunkingService.ChunkMessage(chunkingRequest);
            if (chunks.Count == 0) return ChunkErrors.ChunkingReturnedNoChunks;

            foreach (var chunk in chunks)
            {
                var result = chunk.MarkIndexing();
                if (result.IsFailure) return result.Error;
                chunkRepository.Add(chunk);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new Response(chunks.Count);
        }
    }

    /// <summary>
    /// ChunkCreatedDomainEventHandler — в том же слайсе, где публикуется событие.
    /// Делегирует индексацию через MediatR в Chunks/IndexAll use case.
    /// </summary>
    internal sealed class ChunkCreatedDomainEventHandler(
        ISender sender)
        : DomainEventHandler<ChunkCreatedDomainEvent>
    {
        public override async Task Handle(ChunkCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            await sender.Send(new IndexAll.Command(), cancellationToken);
        }
    }
}