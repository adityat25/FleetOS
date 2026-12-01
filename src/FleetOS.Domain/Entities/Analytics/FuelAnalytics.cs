using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Domain.Entities.Analytics;

public class FuelAnalytics : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public decimal TotalDistanceKm { get; private set; }

    public decimal ExpectedFuelConsumption { get; private set; }

    public decimal ActualFuelConsumption { get; private set; }

    public decimal Mileage { get; private set; }

    public decimal EfficiencyPercentage { get; private set; }

    public DateTime CalculatedAt { get; private set; }

    public Vehicle Vehicle { get; private set; } = null!;

    private FuelAnalytics()
    {
    }

    public FuelAnalytics(
        Guid vehicleId,
        int year,
        int month,
        decimal totalDistanceKm,
        decimal expectedFuelConsumption,
        decimal actualFuelConsumption,
        decimal mileage,
        decimal efficiencyPercentage,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        VehicleId = vehicleId;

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
            DateTime.UtcNow;

        SetCreated(createdBy);
    }
}