using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckBreakdownDto
{
    public Guid Id
    {
        get;
        set;
    }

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

    public Guid? TripId
    {
        get;
        set;
    }

    public string? TripNumber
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

    [OperationalCost]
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
