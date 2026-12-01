using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class VehicleBreakdownRequestBase
{
    public Guid? TripId
    {
        get;
        set;
    }

    public BreakdownTypeEnum BreakdownType
    {
        get;
        set;
    }

    public DateTime BreakdownDate
    {
        get;
        set;
    }

    public string? Location
    {
        get;
        set;
    }

    public string? Reason
    {
        get;
        set;
    }

    public decimal RepairCost
    {
        get;
        set;
    }

    public decimal DowntimeHours
    {
        get;
        set;
    }

    public string? Remarks
    {
        get;
        set;
    }
}

public sealed class CreateVehicleBreakdownRequest
    : VehicleBreakdownRequestBase
{
    public Guid VehicleId
    {
        get;
        set;
    }
}
public sealed class UpdateVehicleBreakdownRequest
    : VehicleBreakdownRequestBase
{
}