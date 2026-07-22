namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardFinancialSummaryDto
{
    public decimal TotalRevenue
    {
        get;
        set;
    }

    public decimal TotalExpenses
    {
        get;
        set;
    }

    public decimal PendingPayments
    {
        get;
        set;
    }

    public decimal PendingEMI
    {
        get;
        set;
    }

    public decimal TotalProfit
    {
        get;
        set;
    }
}