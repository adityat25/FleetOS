using FleetOS.Domain.Entities.Analytics;

namespace FleetOS.Domain.Factories.Analytics;

public static class DriverScoreFactory
{
    public static DriverScore Create(
        Guid driverId,
        int tripsCompleted,
        decimal revenue,
        int breakdowns,
        decimal fuelEfficiency,
        decimal score,
        string? createdBy)
    {
        return new DriverScore(
            driverId,
            tripsCompleted,
            revenue,
            breakdowns,
            fuelEfficiency,
            score,
            DateTime.UtcNow,
            createdBy);
    }
}