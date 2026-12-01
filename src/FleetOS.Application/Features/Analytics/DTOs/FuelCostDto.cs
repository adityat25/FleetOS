namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed class FuelCostDto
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

    public decimal TotalFuelCost
    {
        get;
        set;
    }

    public decimal FuelCostPerKm
    {
        get;
        set;
    }
}
