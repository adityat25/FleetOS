using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.AI;

public sealed class AISessionMessage : BaseEntity<Guid>
{
    public Guid AISessionId { get; private set; }

    public AIMessageRoleEnum Role { get; private set; }

    public string Content { get; private set; } = null!;

    public int Sequence { get; private set; }

    public int PromptTokens { get; private set; }

    public int CompletionTokens { get; private set; }

    public int TotalTokens { get; private set; }

    public AISession AISession { get; private set; } = null!;

    private AISessionMessage()
    {
    }

    internal AISessionMessage(
        Guid aiSessionId,
        AIMessageRoleEnum role,
        string content,
        int sequence,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        AISessionId = aiSessionId;
        Role = role;
        Content = content;
        Sequence = sequence;

        PromptTokens = 0;
        CompletionTokens = 0;
        TotalTokens = 0;

        SetCreated(createdBy);
    }

    public void UpdateContent(
        string content,
        string? updatedBy = "System")
    {
        Content = content;

        SetUpdated(updatedBy);
    }

    public void SetTokenUsage(
        int promptTokens,
        int completionTokens,
        string? updatedBy = "System")
    {
        PromptTokens = promptTokens;
        CompletionTokens = completionTokens;
        TotalTokens = promptTokens + completionTokens;

        SetUpdated(updatedBy);
    }
}