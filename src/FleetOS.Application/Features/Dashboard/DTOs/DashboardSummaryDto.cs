using FleetOS.Application.Authentication;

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

    [OperationalCost]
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