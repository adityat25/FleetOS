using FleetOS.Domain.Common;

namespace FleetOS.Domain.Entities.AI;

public sealed class AISessionUsage : BaseEntity<Guid>
{
    public Guid AISessionId { get; private set; }

    public Guid AISessionMessageId { get; private set; }

    public string RequestId { get; private set; } = null!;

    public int PromptTokens { get; private set; }

    public int CompletionTokens { get; private set; }

    public int TotalTokens { get; private set; }

    public decimal Cost { get; private set; }

    public long LatencyInMilliseconds { get; private set; }

    public bool IsSuccessful { get; private set; }

    public string? ErrorMessage { get; private set; }

    public AISession AISession { get; private set; } = null!;

    public AISessionMessage AISessionMessage { get; private set; } = null!;

    private AISessionUsage()
    {
    }

    internal AISessionUsage(
        Guid aiSessionId,
        Guid aiSessionMessageId,
        string requestId,
        int promptTokens,
        int completionTokens,
        decimal cost,
        long latencyInMilliseconds,
        bool isSuccessful,
        string? errorMessage,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        AISessionId = aiSessionId;
        AISessionMessageId = aiSessionMessageId;

        RequestId = requestId;

        PromptTokens = promptTokens;
        CompletionTokens = completionTokens;
        TotalTokens = promptTokens + completionTokens;

        Cost = cost;
        LatencyInMilliseconds = latencyInMilliseconds;

        IsSuccessful = isSuccessful;
        ErrorMessage = errorMessage;

        SetCreated(createdBy);
    }

    public void MarkAsSuccessful(
        int promptTokens,
        int completionTokens,
        decimal cost,
        long latencyInMilliseconds,
        string requestId,
        string? updatedBy = "System")
    {
        RequestId = requestId;

        PromptTokens = promptTokens;
        CompletionTokens = completionTokens;
        TotalTokens = promptTokens + completionTokens;

        Cost = cost;
        LatencyInMilliseconds = latencyInMilliseconds;

        IsSuccessful = true;
        ErrorMessage = null;

        SetUpdated(updatedBy);
    }

    public void MarkAsFailed(
        string errorMessage,
        long latencyInMilliseconds,
        string? updatedBy = "System")
    {
        IsSuccessful = false;

        ErrorMessage = errorMessage;

        LatencyInMilliseconds = latencyInMilliseconds;

        SetUpdated(updatedBy);
    }
}