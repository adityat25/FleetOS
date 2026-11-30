using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public sealed class TripDetailDto
    : TripDto
{
    public string CustomerName { get; set; }
        = null!;

    public string TruckNumber { get; set; }
        = null!;

    public string DriverName { get; set; }
        = null!;

    public string? RouteCode { get; set; }

    public string SourceLocation { get; set; }
        = null!;

    public string DestinationLocation { get; set; }
        = null!;

    public decimal LoadWeight { get; set; }

    public WeightUnitEnum WeightUnit { get; set; }

    [OperationalCost]
    public decimal TotalExpense { get; set; }

    [OperationalCost]
    public decimal NetProfit { get; set; }

    [OperationalCost]
    public decimal ProfitMargin { get; set; }

    public string? Remarks { get; set; }
    public List<TripStatusHistoryDto>
    StatusHistories
    {
        get;
        set;
    }
    = [];
}