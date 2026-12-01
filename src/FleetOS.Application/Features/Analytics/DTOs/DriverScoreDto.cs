namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed class DriverScoreDto
{
    public Guid DriverId
    {
        get;
        set;
    }

    public string DriverName
    {
        get;
        set;
    } = null!;

    public int CompletedTrips
    {
        get;
        set;
    }

    public int BreakdownCount
    {
        get;
        set;
    }

    public decimal TotalDistanceKm
    {
        get;
        set;
    }

    public decimal? FuelEfficiency
    {
        get;
        set;
    }

    public decimal Score
    {
        get;
        set;
    }
}
