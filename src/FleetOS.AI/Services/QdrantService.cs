using FleetOS.AI.Interfaces;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace FleetOS.AI.Services;

public class QdrantService
    : IQdrantService
{
    private readonly
        QdrantClient _client;

    public QdrantService(
        QdrantClient client)
    {
        _client = client;
    }

    public async Task
        CreateCollectionsAsync()
    {
        if (!await _client
                .CollectionExistsAsync(
                    "fleet-copilot"))
        {
            await _client
                .CreateCollectionAsync(
                    "fleet-copilot",
                    new VectorParams
                    {
                        Size = 1536,
                        Distance =
                            Distance.Cosine
                    });
        }
    }

    public async Task StoreAsync(
        string collection,
        Guid id,
        float[] embedding,
        Dictionary<string, object> payload)
    {
        var point =
            new PointStruct
            {
                Id = new PointId
                {
                    Uuid = id.ToString()
                },
                Vectors = embedding
            };

        foreach (var item in payload)
        {
            point.Payload.Add(
                item.Key,
                item.Value?.ToString());
        }

        await _client.UpsertAsync(
            collection,
            new[] { point });
    }

    public async Task<List<string>>
        SearchAsync(
            string collection,
            float[] embedding,
            int limit = 5)
    {
        var result =
            await _client.SearchAsync(
                collection,
                embedding,
                limit:
                (ulong)limit);

        return result
            .Where(x =>
                x.Payload.ContainsKey(
                    "text"))
            .Select(x =>
                x.Payload["text"]
                    .ToString())
            .ToList();
    }
}