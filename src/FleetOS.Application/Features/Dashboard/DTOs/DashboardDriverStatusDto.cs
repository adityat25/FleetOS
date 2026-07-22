namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardDriverStatusDto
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