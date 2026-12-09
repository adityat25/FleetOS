namespace FleetOS.Domain.Entities.Billings;

public sealed class TripPricingSnapshot
{
    public Guid TripId { get; init; }
    public Guid CustomerId { get; init; }
    public Guid? RouteId { get; init; }
    public int VehicleTypeId { get; init; }
    public DateOnly BookingDate { get; init; }
    public Guid? AgreementId { get; init; }
    public int? AgreementVersion { get; init; }
    public string? SourceReference { get; init; }
    public decimal BookedFreight { get; init; }
    public string Currency { get; init; } = "INR";
    public DateTime RecordedAt { get; init; }
}
