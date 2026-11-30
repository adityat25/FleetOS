using FleetOS.Application.Authentication;

namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardTripSummaryDto
{
    public int TripsThisMonth
    {
        get;
        set;
    }

    public int ActiveTrips
    {
        get;
        set;
    }

    public int CompletedTrips
    {
        get;
        set;
    }

    [OperationalCost]
    public decimal AverageTripProfit
    {
        get;
        set;
    }
}