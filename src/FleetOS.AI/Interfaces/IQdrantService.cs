namespace FleetOS.AI.Interfaces;

public interface IQdrantService
{
    Task CreateCollectionsAsync();

    Task StoreAsync(
        string collection,
        Guid id,
        float[] embedding,
        Dictionary<string, object> payload);

    Task<List<string>>
        SearchAsync(
            string collection,
            float[] embedding,
            int limit = 5);
}