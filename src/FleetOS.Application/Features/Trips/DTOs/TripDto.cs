using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public class TripDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public string TripNumber { get; set; } = null!;

    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = null!;

    public Guid VehicleId { get; set; }

    public string VehicleNumber { get; set; } = null!;

    public Guid DriverId { get; set; }

    public string DriverName { get; set; } = null!;

    public TripStatusEnum TripStatus { get; set; }

    public TripTypeEnum TripType { get; set; }

    public DateTime BookingDate { get; set; }

    public string SourceLocation { get; set; } = null!;

    public string DestinationLocation { get; set; } = null!;

    [OperationalCost]
    public decimal FreightAmount { get; set; }

    [OperationalCost]
    public decimal AdvanceAmount { get; set; }

    [OperationalCost]
    public decimal BalanceAmount { get; set; }
}