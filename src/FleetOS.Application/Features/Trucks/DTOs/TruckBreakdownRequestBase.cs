using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckBreakdownRequestBase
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

public sealed class CreateTruckBreakdownRequest
    : TruckBreakdownRequestBase
{
    public Guid TruckId
    {
        get;
        set;
    }
}
public sealed class UpdateTruckBreakdownRequest
    : TruckBreakdownRequestBase
{
}