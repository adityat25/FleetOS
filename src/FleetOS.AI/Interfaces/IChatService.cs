namespace FleetOS.AI.Interfaces;

public interface IChatService
{
    Task<string> AskAsync(
        string prompt,
        CancellationToken cancellationToken = default,
        IReadOnlyList<string>? recentQuestions = null,
        string? maintenanceContext = null);
}
