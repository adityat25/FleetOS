using FleetOS.AI.Constants;
using FleetOS.AI.Interfaces;

namespace FleetOS.AI.Services;

public class RetrievalService
    : IRetrievalService
{
    private readonly
        IEmbeddingService
            _embeddingService;

    private readonly
        IQdrantService
            _qdrantService;

    public RetrievalService(
        IEmbeddingService
            embeddingService,
        IQdrantService
            qdrantService)
    {
        _embeddingService =
            embeddingService;

        _qdrantService =
            qdrantService;
    }

    public async Task<List<string>>
        RetrieveAsync(
            string query)
    {
        var embedding =
            await _embeddingService
                .GenerateAsync(query);

        return await _qdrantService
            .SearchAsync(
                CollectionNames.FleetCopilot,
                embedding);
    }
}
