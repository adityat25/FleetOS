namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed class FuelCostDto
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
