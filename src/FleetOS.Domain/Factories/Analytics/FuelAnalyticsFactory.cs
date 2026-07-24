using FleetOS.Domain.Entities.Analytics;

namespace FleetOS.Domain.Factories;

public static class FuelAnalyticsFactory
{
    public static FuelAnalytics Create(
        Guid truckId,
        int year,
        int month,
        decimal totalDistance,
        decimal expectedFuel,
        decimal actualFuel,
        decimal mileage,
        decimal efficiency,
        string? createdBy)
    {
        return new FuelAnalytics(
            truckId,
            year,
            month,
            totalDistance,
            expectedFuel,
            actualFuel,
            mileage,
            efficiency,
            DateTime.UtcNow,
            createdBy);
    }
}