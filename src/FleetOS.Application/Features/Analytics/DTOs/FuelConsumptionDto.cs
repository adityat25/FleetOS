namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed class FuelConsumptionDto
{
    public Guid VehicleId
    {
        get;
        set;
    }

    public string VehicleNumber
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
