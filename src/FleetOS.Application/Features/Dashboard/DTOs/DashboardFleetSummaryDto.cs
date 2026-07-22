namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardFleetSummaryDto
{
    public int TotalTrucks
    {
        get;
        set;
    }

    public int AvailableTrucks
    {
        get;
        set;
    }

    public int TrucksOnTrip
    {
        get;
        set;
    }

    public int BreakdownTrucks
    {
        get;
        set;
    }

    public int MaintenanceTrucks
    {
        get;
        set;
    }
}