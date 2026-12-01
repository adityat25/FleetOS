namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardFleetSummaryDto
{
    public int TotalVehicles
    {
        get;
        set;
    }

    public int AvailableVehicles
    {
        get;
        set;
    }

    public int VehiclesOnTrip
    {
        get;
        set;
    }

    public int BreakdownVehicles
    {
        get;
        set;
    }

    public int MaintenanceVehicles
    {
        get;
        set;
    }
}