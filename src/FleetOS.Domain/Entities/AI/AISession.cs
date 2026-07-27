using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.AI;

public sealed class AISession : BaseEntity<Guid>
{
    public string SessionNumber { get; private set; } = null!;

    public string Title { get; private set; } = null!;

    public Guid? UserId { get; private set; }
    public Guid CorrelationId { get; private set; }

    public AISessionTypeEnum SessionType { get; private set; }

    public AISessionStatusEnum Status { get; private set; }

    public AIProviderEnum Provider { get; private set; }

    public string Model { get; private set; } = null!;

    public string SystemPrompt { get; private set; } = null!;

    public decimal Temperature { get; private set; }

    public DateTime StartedOn { get; private set; }

    public DateTime? CompletedOn { get; private set; }

    public DateTime LastActivityOn { get; private set; }

    public string? ErrorMessage { get; private set; }

    public ICollection<AISessionMessage>
        Messages
    { get; private set; } = [];

    public ICollection<AISessionUsage>
        UsageLogs
    { get; private set; } = [];

    public ICollection<AIToolExecution>
        ToolExecutions
    { get; private set; } = [];

    public ICollection<AIRetrievedDocument>
        RetrievedDocuments
    { get; private set; } = [];

    private AISession()
    {
    }

    internal AISession(
        string sessionNumber,
        string title,
        Guid userId,
        AISessionTypeEnum sessionType,
        AIProviderEnum provider,
        string model,
        string systemPrompt,
        decimal temperature,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        SessionNumber = sessionNumber;
        Title = title;
        UserId = userId;

        SessionType = sessionType;
        Status = AISessionStatusEnum.Pending;

        Provider = provider;
        Model = model;

        SystemPrompt = systemPrompt;
        Temperature = temperature;

        StartedOn = DateTime.UtcNow;
        LastActivityOn = StartedOn;

        SetCreated(createdBy);
    }

    public void Start(
        string? updatedBy = "System")
    {
        Status = AISessionStatusEnum.Running;

        StartedOn = DateTime.UtcNow;
        LastActivityOn = StartedOn;

        ErrorMessage = null;

        SetUpdated(updatedBy);
    }

    public void Complete(
        string? updatedBy = "System")
    {
        Status = AISessionStatusEnum.Completed;

        CompletedOn = DateTime.UtcNow;
        LastActivityOn = CompletedOn.Value;

        SetUpdated(updatedBy);
    }

    public void Fail(
        string errorMessage,
        string? updatedBy = "System")
    {
        Status = AISessionStatusEnum.Failed;

        ErrorMessage = errorMessage;

        CompletedOn = DateTime.UtcNow;
        LastActivityOn = CompletedOn.Value;

        SetUpdated(updatedBy);
    }

    public void Cancel(
        string? updatedBy = "System")
    {
        Status = AISessionStatusEnum.Cancelled;

        CompletedOn = DateTime.UtcNow;
        LastActivityOn = CompletedOn.Value;

        SetUpdated(updatedBy);
    }

    public void UpdateTitle(
        string title,
        string? updatedBy = "System")
    {
        Title = title;

        SetUpdated(updatedBy);
    }

    public void UpdateActivity(
        string? updatedBy = "System")
    {
        LastActivityOn = DateTime.UtcNow;

        SetUpdated(updatedBy);
    }

    public void UpdateModel(
        AIProviderEnum provider,
        string model,
        decimal temperature,
        string? updatedBy = "System")
    {
        Provider = provider;
        Model = model;
        Temperature = temperature;

        SetUpdated(updatedBy);
    }
}