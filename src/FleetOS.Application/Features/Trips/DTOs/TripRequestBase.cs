using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public abstract class TripRequestBase
{
    public Guid CustomerId { get; set; }

    public Guid VehicleId { get; set; }

    public Guid DriverId { get; set; }

    public Guid? RouteId { get; set; }

    public string SourceLocation { get; set; } = null!;

    public string DestinationLocation { get; set; } = null!;

    public DateTime BookingDate { get; set; }

    public decimal FreightAmount { get; set; }

    public decimal? LoadWeight { get; set; }

    public WeightUnitEnum? WeightUnit { get; set; }

    public IReadOnlyList<Guid>? AttachedVehicleIds { get; set; }

    public TripTypeEnum TripType { get; set; }

    public string? Remarks { get; set; }
}

public sealed class CreateTripRequest
    : TripRequestBase
{
}

public sealed class UpdateTripRequest
    : TripRequestBase
{
}
