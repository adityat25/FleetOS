using FleetOS.AI.Configuration;
using FleetOS.AI.Interfaces;
using FleetOS.AI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Qdrant.Client;

namespace FleetOS.AI.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFleetAi(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AiOptions>(
            configuration.GetSection(
                AiOptions.SectionName));

        services.Configure<QdrantOptions>(
            configuration.GetSection(
                QdrantOptions.SectionName));

        services.AddSingleton<QdrantClient>(sp =>
        {
            var options = sp
                .GetRequiredService<
                    IOptions<QdrantOptions>>()
                .Value;

            return new QdrantClient(
                options.Host,
                options.Port);
        });

        services.AddScoped<IChatService, AiChatService>();
        services.AddScoped<IEmbeddingService, EmbeddingService>();
        services.AddScoped<IQdrantService, QdrantService>();
        services.AddScoped<IRetrievalService, RetrievalService>();
        services.AddScoped<IFleetCopilotService, FleetCopilotService>();

        return services;
    }
}
