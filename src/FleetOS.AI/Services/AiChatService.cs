using FleetOS.AI.Configuration;
using FleetOS.AI.Interfaces;
using FleetOS.AI.Prompts;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace FleetOS.AI.Services;

public sealed class AiChatService : IChatService
{
    private readonly ChatClient _chatClient;

    public AiChatService(IOptions<AiOptions> options)
    {
        var settings = options.Value;
        var client = new OpenAIClient(
            new ApiKeyCredential(settings.ApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(settings.BaseUrl) });
        _chatClient = client.GetChatClient(settings.ChatModel);
    }

    public async Task<string> AskAsync(
        string prompt,
        CancellationToken cancellationToken = default,
        IReadOnlyList<string>? recentQuestions = null,
        string? maintenanceContext = null)
    {
        var messages = new List<ChatMessage> { new SystemChatMessage(FleetCopilotPrompt.System) };
        if (recentQuestions is { Count: > 0 })
        {
            messages.Add(new UserChatMessage(
                "Earlier questions, oldest first:\n" + string.Join("\n", recentQuestions)));
        }
        if (maintenanceContext is not null)
            messages.Add(new UserChatMessage("FleetOS maintenance estimates in dashboard order:\n" + maintenanceContext));
        messages.Add(new UserChatMessage(prompt));

        var response = await _chatClient.CompleteChatAsync(messages, null, cancellationToken);
        return string.Concat(response.Value.Content.Select(part => part.Text));
    }
}
