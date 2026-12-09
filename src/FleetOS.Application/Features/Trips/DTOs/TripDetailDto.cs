using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public sealed class TripDetailDto
    : TripDto
{
    public string? RouteCode { get; set; }

    public Guid? RouteId { get; set; }

    public DateTime? ActualStartDate { get; set; }

    public DateTime? ActualEndDate { get; set; }

    public decimal ActualDistanceKm { get; set; }

    public decimal? ActualFuelLiters { get; set; }

    public decimal? LoadWeight { get; set; }

    public WeightUnitEnum? WeightUnit { get; set; }

    public bool VehicleUsesFuel { get; set; }

    public List<TripVehicleAttachmentDto> VehicleAttachments { get; set; } = [];
    public List<TripCrewMemberDto> Crew { get; set; } = [];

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

public sealed record TripCrewMemberDto(Guid Id, string Name, VehicleCrewRole Role);

public sealed record TripVehicleAttachmentDto(Guid VehicleId, string VehicleNumber, VehicleTypeEnum VehicleType)
{
    public Guid Id => VehicleId;
}
