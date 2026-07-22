namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed class FuelConsumptionDto
{
    public Guid TruckId
    {
        get;
        set;
    }

    public string TruckNumber
    {
        get;
        set;
    } = null!;

    public decimal TotalDistanceKm
    {
        get;
        set;
    }

    public decimal TotalFuelLiters
    {
        get;
        set;
    }

    public decimal MileageKmPerLiter
    {
        get;
        set;
    }
}
