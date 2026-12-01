namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed class FleetKpiDto
{
    public decimal? AverageMileage
    {
        get;
        set;
    }

    public decimal AverageProfitMargin
    {
        get;
        set;
    }

    public decimal FleetUtilizationPercentage
    {
        get;
        set;
    }

    public decimal RevenuePerVehicle
    {
        get;
        set;
    }
}
