using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Domain.Entities.Analytics;

public class FuelAnalytics : BaseEntity<Guid>
{
    public Guid TruckId { get; private set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public decimal TotalDistanceKm { get; private set; }

    public decimal ExpectedFuelConsumption { get; private set; }

    public decimal ActualFuelConsumption { get; private set; }

    public decimal Mileage { get; private set; }

    public decimal EfficiencyPercentage { get; private set; }

    public DateTime CalculatedAt { get; private set; }

    public Truck Truck { get; private set; } = null!;

    private FuelAnalytics()
    {
    }

    internal FuelAnalytics(
        Guid truckId,
        int year,
        int month,
        decimal totalDistanceKm,
        decimal expectedFuelConsumption,
        decimal actualFuelConsumption,
        decimal mileage,
        decimal efficiencyPercentage,
        DateTime calculatedAt,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        TruckId = truckId;

        Year = year;

        Month = month;

        TotalDistanceKm = totalDistanceKm;

        ExpectedFuelConsumption =
            expectedFuelConsumption;

        ActualFuelConsumption =
            actualFuelConsumption;

        Mileage = mileage;

        EfficiencyPercentage =
            efficiencyPercentage;

        CalculatedAt =
            calculatedAt;

        SetCreated(createdBy);
    }
}