using FleetOS.AI.Configuration;
using FleetOS.AI.Interfaces;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace FleetOS.AI.Services;

public class AiChatService
    : IChatService
{
    private readonly
        ChatClient _chatClient;

    public AiChatService(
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

        _chatClient =
            client.GetChatClient(
                settings.ChatModel);
    }

    public async Task<string>
        AskAsync(
            string prompt,
            CancellationToken cancellationToken = default)
    {
        var response =
            await _chatClient
                .CompleteChatAsync(
                    new[]
                    {
                        new UserChatMessage(
                            prompt)
                    },
                    null,
                    cancellationToken);

        return response
            .Value
            .Content[0]
            .Text;
    }
}