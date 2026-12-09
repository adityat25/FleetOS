namespace FleetOS.Domain.Entities.Analytics;

public sealed class FleetCashForecastSnapshot
{
    public Guid Id { get; init; }
    public DateOnly From { get; init; }
    public DateTime AsOf { get; init; }
    public string Scenario { get; init; } = null!;
    public string PublishedBy { get; init; } = null!;
    public string Payload { get; init; } = null!;
}
