using FleetOS.AI.Interfaces;

namespace FleetOS.AI.Services;

public class FleetCopilotService
    : IFleetCopilotService
{
    private readonly
        IChatService
            _chatService;

    public FleetCopilotService(
        IChatService
            chatService)
    {
        _chatService =
            chatService;
    }

    public async Task<string>
        AskAsync(
            string question)
    {
        var prompt = $"""
            You are FleetOS AI Copilot.

            Answer the following
            fleet management question.

            Question:

            {question}
            """;

        return await
            _chatService
                .AskAsync(prompt);
    }
}