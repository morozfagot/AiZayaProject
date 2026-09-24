using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace AiZaya.Shared.Infrastructure.Qdrant;

public sealed class QdrantVectorStore(QdrantClient client)
{
    private const string CollectionKey = "source";

    public async Task UpsertAsync(
        Guid id,
        IReadOnlyList<float> vector,
        IReadOnlyDictionary<string, string> payload,
        CancellationToken cancellationToken = default)
    {
        if (!payload.TryGetValue(CollectionKey, out var collectionName) || string.IsNullOrWhiteSpace(collectionName))
        {
            throw new ArgumentException($"Payload must contain non-empty '{CollectionKey}' key (Qdrant collection name).", nameof(payload));
        }

        var dimension = (ulong)vector.Count;
        await EnsureCollectionAsync(collectionName, dimension, Distance.Cosine, cancellationToken);

        var point = new PointStruct
        {
            Id = id,
            Vectors = vector.ToArray(),
        };

        foreach (var (key, value) in payload)
        {
            point.Payload.Add(key, value);
        }

        await client.UpsertAsync(collectionName, new[] { point }, cancellationToken: cancellationToken);
    }

    public async Task DeleteAsync(Guid id, IReadOnlyDictionary<string, string> payload, CancellationToken cancellationToken = default)
    {
        if (!payload.TryGetValue(CollectionKey, out var collectionName) || string.IsNullOrWhiteSpace(collectionName))
        {
            throw new ArgumentException($"Payload must contain non-empty '{CollectionKey}' key (Qdrant collection name).", nameof(payload));
        }

        await client.DeleteAsync(collectionName, id, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<RetrievedPoint>> RetrieveAsync(
        IReadOnlyList<Guid> ids,
        IReadOnlyDictionary<string, string> payload,
        bool withPayload = true,
        bool withVectors = true,
        CancellationToken cancellationToken = default)
    {
        if (!payload.TryGetValue(CollectionKey, out var collectionName) || string.IsNullOrWhiteSpace(collectionName))
        {
            throw new ArgumentException($"Payload must contain non-empty '{CollectionKey}' key (Qdrant collection name).", nameof(payload));
        }

        var pointIds = ids.Select(id => (PointId)id).ToList();
        
        var result = await client.RetrieveAsync(
            collectionName,
            pointIds,
            withPayload,
            withVectors,
            cancellationToken: cancellationToken);

        return result;
    }

    public async Task<IReadOnlyList<ScoredPoint>> SearchAsync(
        IReadOnlyList<float> vector,
        uint limit,
        IReadOnlyDictionary<string, string> payload,
        CancellationToken cancellationToken = default)
    {
        if (!payload.TryGetValue(CollectionKey, out var collectionName) || string.IsNullOrWhiteSpace(collectionName))
        {
            throw new ArgumentException($"Payload must contain non-empty '{CollectionKey}' key (Qdrant collection name).", nameof(payload));
        }

        var query = new Query
        {
            Nearest = vector.ToArray(),
        };

        var result = await client.QueryAsync(
            collectionName,
            query,
            null,
            usingVector: null,
            filter: null,
            scoreThreshold: null,
            searchParams: null,
            limit,
            offset: 0,
            payloadSelector: true,
            vectorsSelector: true,
            readConsistency: null,
            shardKeySelector: null,
            new LookupLocation(),
            null,
            cancellationToken);

        return result;
    }

    public async Task<bool> CollectionExistsAsync(string collectionName, CancellationToken cancellationToken = default)
    {
        return await client.CollectionExistsAsync(collectionName, cancellationToken);
    }

    public async Task DeleteCollectionAsync(string collectionName, CancellationToken cancellationToken = default)
    {
        await client.DeleteCollectionAsync(collectionName, cancellationToken: cancellationToken);
    }

    private async Task EnsureCollectionAsync(
        string name,
        ulong dimension,
        Distance distance,
        CancellationToken cancellationToken)
    {
        if (await client.CollectionExistsAsync(name, cancellationToken))
        {
            return;
        }

        await client.CreateCollectionAsync(
            name,
            new VectorParams { Size = dimension, Distance = distance },
            cancellationToken: cancellationToken);
    }
}
