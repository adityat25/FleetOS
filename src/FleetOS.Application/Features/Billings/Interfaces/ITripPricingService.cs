using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Billings.Interfaces;

public interface ITripPricingService
{
    Task<Result<Guid>> CreateAgreementAsync(CustomerRateInput input, string actor, CancellationToken ct);
    Task<Result> DeactivateAgreementAsync(Guid id, string actor, CancellationToken ct);
    Task<PagedResult<CustomerRateDto>> ListAgreementsAsync(RateAgreementQuery query, CancellationToken ct);
    Task<TripRateQuote?> QuoteAsync(Guid customerId, Guid vehicleId, Guid? routeId, DateTime bookingDate, CancellationToken ct);
    Task<TripPricingRecord?> GetBookedPriceAsync(Guid tripId, CancellationToken ct);
}
