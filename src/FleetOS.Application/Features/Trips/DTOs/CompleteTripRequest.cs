namespace FleetOS.Application.Features.Trips.DTOs;

public sealed class CompleteTripRequest
{
    public Guid? EndOdometerHistoryId
    {
        get;
        set;
    }

    public DateTime ActualEndDate
    {
        get;
        set;
    }

    public decimal ActualDistanceKm
    {
        get;
        set;
    }

    public decimal? ActualFuelLiters
    {
        get;
        set;
    }

    public decimal ActualTravelHours
    {
        get;
        set;
    }

    public decimal ActualTollAmount
    {
        get;
        set;
    }
}
