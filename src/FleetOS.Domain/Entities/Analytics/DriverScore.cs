using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Drivers;

    namespace FleetOS.Domain.Entities.Analytics;

    public class DriverScore : BaseEntity<Guid>
    {
        public Guid DriverId { get; private set; }

        public int TripsCompleted { get; private set; }

        public decimal RevenueGenerated { get; private set; }

        public int BreakdownCount { get; private set; }

        public decimal FuelEfficiency { get; private set; }

        public decimal EfficiencyScore { get; private set; }

        public DateTime CalculatedAt { get; private set; }

        public Driver Driver { get; private set; } = null!;
    private DriverScore()
    {
    }

    public DriverScore(
        Guid driverId,
        int tripsCompleted,
        decimal revenueGenerated,
        int breakdownCount,
        decimal fuelEfficiency,
        decimal efficiencyScore,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        DriverId = driverId;

        TripsCompleted = tripsCompleted;

        RevenueGenerated = revenueGenerated;

        BreakdownCount = breakdownCount;

        FuelEfficiency = fuelEfficiency;

        EfficiencyScore = efficiencyScore;

        CalculatedAt = DateTime.UtcNow;

        SetCreated(createdBy);
    }
    public void UpdateScore(
    int tripsCompleted,
    decimal revenueGenerated,
    int breakdownCount,
    decimal fuelEfficiency,
    decimal efficiencyScore,
    string? updatedBy)
    {
        TripsCompleted = tripsCompleted;

        RevenueGenerated = revenueGenerated;

        BreakdownCount = breakdownCount;

        FuelEfficiency = fuelEfficiency;

        EfficiencyScore = efficiencyScore;

        CalculatedAt = DateTime.UtcNow;

        SetUpdated(updatedBy);
    }
}
