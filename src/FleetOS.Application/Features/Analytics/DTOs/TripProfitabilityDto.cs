namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed class TripProfitabilityDto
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

    public string CustomerName
    {
        get;
        set;
    } = null!;

    public decimal Revenue
    {
        get;
        set;
    }

    public decimal Expense
    {
        get;
        set;
    }

    public decimal Profit
    {
        get;
        set;
    }

    public decimal ProfitMargin
    {
        get;
        set;
    }
}
