namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardRevenueChartDto
{
    public string Month
    {
        get;
        set;
    } = null!;

    public decimal Amount
    {
        get;
        set;
    }
}