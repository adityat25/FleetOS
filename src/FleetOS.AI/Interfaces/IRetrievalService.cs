namespace FleetOS.AI.Interfaces;

public interface IRetrievalService
{
    Task<List<string>>
        RetrieveAsync(
            string query);
}