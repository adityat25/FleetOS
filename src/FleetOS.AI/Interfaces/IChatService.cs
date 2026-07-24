namespace FleetOS.AI.Interfaces;

public interface IChatService
{
    Task<string> AskAsync(
        string prompt,
        CancellationToken cancellationToken = default);
}