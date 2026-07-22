namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardMonthlyProfitDto
{
    public int Year
    {
        get;
        set;
    }

    public int Month
    {
        get;
        set;
    }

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
}