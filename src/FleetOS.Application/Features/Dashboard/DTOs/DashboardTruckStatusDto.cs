namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardTruckStatusDto
{
    public string Status
    {
        get;
        set;
    } = null!;

    public int Count
    {
        get;
        set;
    }
}