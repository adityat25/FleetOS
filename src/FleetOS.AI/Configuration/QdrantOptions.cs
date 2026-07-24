namespace FleetOS.AI.Configuration;

public class QdrantOptions
{
    public const string SectionName =
        "Qdrant";

    public string Host { get; set; }
        = string.Empty;

    public int Port { get; set; }
}
