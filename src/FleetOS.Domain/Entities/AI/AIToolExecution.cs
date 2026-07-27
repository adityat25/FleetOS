using FleetOS.Domain.Common;

namespace FleetOS.Domain.Entities.AI;

public sealed class AIToolExecution : BaseEntity<Guid>
{
    public Guid AISessionId { get; private set; }

    public string ToolName { get; private set; } = null!;

    public string Input { get; private set; } = null!;

    public string? Output { get; private set; }

    public bool IsSuccessful { get; private set; }

    public long ExecutionTimeInMilliseconds { get; private set; }

    public string? ErrorMessage { get; private set; }

    public AISession AISession { get; private set; } = null!;

    private AIToolExecution()
    {
    }

    internal AIToolExecution(
        Guid aiSessionId,
        string toolName,
        string input,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        AISessionId = aiSessionId;

        ToolName = toolName;
        Input = input;

        IsSuccessful = false;
        ExecutionTimeInMilliseconds = 0;

        SetCreated(createdBy);
    }

    public void MarkAsSuccessful(
        string output,
        long executionTimeInMilliseconds,
        string? updatedBy = "System")
    {
        Output = output;

        ExecutionTimeInMilliseconds = executionTimeInMilliseconds;

        IsSuccessful = true;
        ErrorMessage = null;

        SetUpdated(updatedBy);
    }

    public void MarkAsFailed(
        string errorMessage,
        long executionTimeInMilliseconds,
        string? updatedBy = "System")
    {
        ErrorMessage = errorMessage;

        ExecutionTimeInMilliseconds = executionTimeInMilliseconds;

        IsSuccessful = false;

        SetUpdated(updatedBy);
    }
}