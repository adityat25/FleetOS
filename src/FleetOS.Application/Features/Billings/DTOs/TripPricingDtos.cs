using System.ComponentModel.DataAnnotations;
using FleetOS.Application.Common.Pagination;

namespace FleetOS.Application.Features.Billings.DTOs;

public sealed class CustomerRateInput
{
    public Guid CustomerId { get; init; }
    public Guid? RouteId { get; init; }
    public int VehicleTypeId { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveUntil { get; init; }
    [Range(typeof(decimal), "0.01", "999999999999")] public decimal Rate { get; init; }
    [Required, StringLength(300)] public string SourceReference { get; init; } = "";
}

public sealed class RateAgreementQuery : PagedRequest
{
    public Guid? CustomerId { get; init; }
    public bool ActiveOnly { get; init; }
}

public sealed record CustomerRateDto(Guid Id, Guid CustomerId, string CustomerName, Guid? RouteId, string? RouteCode,
    int VehicleTypeId, string VehicleType, DateOnly EffectiveFrom, DateOnly? EffectiveUntil, decimal Rate,
    string Currency, string SourceReference, int Version, bool IsActive);

public sealed record TripRateQuote(Guid AgreementId, int Version, decimal Rate, string Currency, string SourceReference);
public sealed record TripPricingRecord(Guid TripId, decimal BookedFreight, string Currency, DateOnly BookingDate,
    Guid? AgreementId, int? AgreementVersion, string? SourceReference);
