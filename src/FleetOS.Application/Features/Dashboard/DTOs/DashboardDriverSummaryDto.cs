namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardDriverSummaryDto
{
    public int TotalDrivers
    {
        get;
        set;
    }

    public int AvailableDrivers
    {
        get;
        set;
    }

    public int DriversOnTrip
    {
        get;
        set;
    }

    public int InactiveDrivers
    {
        get;
        set;
    }
}