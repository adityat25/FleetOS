namespace FleetOS.AI.Interfaces;

public interface IFleetCopilotService
{
    Task<string> AskAsync(
        string question);
}
