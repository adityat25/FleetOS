using FleetOS.AI.Configuration;
using FleetOS.AI.Interfaces;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Embeddings;
using System.ClientModel;

namespace FleetOS.AI.Services;

public class EmbeddingService
    : IEmbeddingService
{
    private readonly EmbeddingClient
        _embeddingClient;

    public EmbeddingService(
    IOptions<AiOptions> options)
    {
        var settings =
            options.Value;

        var client =
            new OpenAIClient(
                new ApiKeyCredential(
                    settings.ApiKey),

                new OpenAIClientOptions
                {
                    Endpoint =
                        new Uri(
                            settings.BaseUrl)
                });

        _embeddingClient =
            client.GetEmbeddingClient(
                settings.EmbeddingModel);
    }

    public async Task<float[]>
    GenerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var response =
            await _embeddingClient
                .GenerateEmbeddingAsync(
                    text,
                    null,
                    cancellationToken);

        return response
            .Value
            .ToFloats()
            .ToArray();
    }
}