using FleetOS.Application.Authentication;

namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardRecentTripDto
{
    public Guid TripId
    {
        get;
        set;
    }

    public string TripNumber
    {
        get;
        set;
    } = null!;

    public string VehicleNumber
    {
        get;
        set;
    } = null!;

    public string DriverName
    {
        get;
        set;
    } = null!;

    public string CustomerName
    {
        get;
        set;
    } = null!;

    [OperationalCost]
    public decimal Revenue
    {
        get;
        set;
    }

    public string Status
    {
        get;
        set;
    } = null!;
}