namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardSummaryDto
{
    public DashboardFleetSummaryDto Fleet
    {
        get;
        set;
    } = new();

    public DashboardDriverSummaryDto Drivers
    {
        get;
        set;
    } = new();

    public DashboardFinancialSummaryDto Financial
    {
        get;
        set;
    } = new();

    public DashboardTripSummaryDto Trips
    {
        get;
        set;
    } = new();
}