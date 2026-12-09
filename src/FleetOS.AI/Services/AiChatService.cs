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
    private readonly Lazy<ChatClient> _chatClient;

    public AiChatService(IOptions<AiOptions> options)
    {
        _chatClient = new Lazy<ChatClient>(() =>
        {
            var settings = options.Value;
            if (string.IsNullOrWhiteSpace(settings.ApiKey) || string.IsNullOrWhiteSpace(settings.ChatModel) ||
                !Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var endpoint))
                throw new ChatProviderUnavailableException();
            var client = new OpenAIClient(
                new ApiKeyCredential(settings.ApiKey),
                new OpenAIClientOptions { Endpoint = endpoint });
            return client.GetChatClient(settings.ChatModel);
        });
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
            messages.Add(new UserChatMessage("Authorized FleetOS records in display order:\n" + maintenanceContext));
        messages.Add(new UserChatMessage(prompt));

        var response = await _chatClient.Value.CompleteChatAsync(messages, null, cancellationToken);
        return string.Concat(response.Value.Content.Select(part => part.Text));
    }
}
