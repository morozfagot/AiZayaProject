using AiZaya.Modules.SessionHistory.Domain.Chunks;
using AiZaya.Modules.SessionHistory.Domain.Chunks.Events;
using AiZaya.Modules.SessionHistory.Domain.Embedders;
using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.Embeddings;
using AiZaya.Shared.Feature.Messaging;
using AiZaya.Shared.Feature.Validators;
using Dapper;
using FluentValidation;
using MediatR;
using System.Data.Common;

namespace AiZaya.Modules.SessionHistory.Feature.Chunks;

/// <summary>
/// Use case: батч-индексация всех неиндексированных чанков.
/// EmbedderProviderConfig получается через Dapper-запрос прямо в use case.
/// Неиндексированные чанки — через IChunkRepository.GetNonIndexedAsync.
/// Вызывается из ChunkCreatedDomainEventHandler (Chunks/Create) и
/// SessionIndexingStartedDomainEventHandler (Sessions/StartIndexing) через MediatR.
/// </summary>
internal static class IndexAll
{
    public sealed record Command : ICommand<Response>;

    public sealed record Response(int IndexedCount);

    internal sealed class Handler(
        IDbConnectionFactory dbConnectionFactory,
        IEmbeddingGenerator embeddingGenerator,
        IChunkRepository chunkRepository,
        IVectorChunkRepository vectorChunkRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
            await using DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

            // Dapper-запрос: активный эмбеддер + провайдер → EmbedderProviderConfig
            var config = await connection.QuerySingleOrDefaultAsync<EmbedderProviderConfig>(@"
                SELECT
                    p.type AS ProviderType,
                    p.base_url AS BaseUrl,
                    p.api_key_reference AS ApiKey,
                    e.model_name AS ModelName,
                    e.dimension AS VectorDimension,
                    p.timeout_ms AS TimeoutMs,
                    p.tokens_per_minute AS TokensPerMinute,
                    p.requests_per_minute AS RequestsPerMinute
                FROM embedders.embedders e
                JOIN embedders.providers p ON p.id = e.provider_id
                WHERE e.active_status = 'active'
                LIMIT 1", transaction);

            if (config is null) return EmbedderErrors.NoActiveEmbedder;

            var dimension = Dimension.Create(config.VectorDimension).Value;

            var chunks = await chunkRepository.GetNotIndexedDimensionAsync(dimension, cancellationToken);
            if (chunks.Count == 0) return new Response(0);

            var texts = chunks.Select(c => c.Content.Value).ToList();
            var vectors = await embeddingGenerator.GenerateAsync(config, texts, cancellationToken);

            var indexed = 0;
            foreach (var chunk in chunks)
            {
                if (!vectors.TryGetValue(chunk.Content.Value, out var vector)) continue;

                vectorChunkRepository.Add(chunk, vector);
                chunk.MarkIndexed(dimension);
                chunkRepository.Update(chunk);
                indexed++;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new Response(indexed);
        }
    }

    /// <summary>
    /// ChunkIndexedDomainEventHandler — в том же слайсе, где публикуется событие.
    /// Делегирует проверку сообщения через MediatR в Messages/CheckIndexed.
    /// </summary>
    internal sealed class ChunkIndexedDomainEventHandler(
        ISender sender)
        : DomainEventHandler<ChunkIndexedDomainEvent>
    {
        public override async Task Handle(ChunkIndexedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            await sender.Send(new Messages.CheckIndexed.Command(domainEvent.MessageId, domainEvent.Dimension), cancellationToken);
        }
    }
}