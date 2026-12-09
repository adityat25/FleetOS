using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Billings;

[Route("api/trip-pricing")]
public sealed class TripPricingController(ITripPricingService pricing, IMaintenanceScheduleService fleet) : BaseController
{
    private string Actor => User.Identity?.Name ?? "Staff";

    [Authorize(Policy = FleetPermissions.Billing)]
    [HttpGet("vehicle-types")]
    public Task<List<VehicleTypeLookup>> VehicleTypes(CancellationToken ct) => fleet.GetTypesAsync(null, ct);

    [Authorize(Policy = FleetPermissions.Billing)]
    [HttpGet("agreements")]
    public async Task<ActionResult<PagedResult<CustomerRateDto>>> Agreements(
        [FromQuery] RateAgreementQuery query, CancellationToken ct) =>
        query.PageNumber is > 0 and <= 1_000_000 && query.PageSize > 0 ? await pricing.ListAgreementsAsync(query, ct)
            : BadRequest(new { message = "Use a positive page number and page size." });

    [Authorize(Policy = FleetPermissions.Billing)]
    [HttpPost("agreements")]
    public async Task<IActionResult> Create(CustomerRateInput input, CancellationToken ct) =>
        HandleResponse(await pricing.CreateAgreementAsync(input, Actor, ct));

    [Authorize(Policy = FleetPermissions.Billing)]
    [HttpPost("agreements/{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        HandleResponse(await pricing.DeactivateAgreementAsync(id, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpGet("quote")]
    public async Task<ActionResult<TripRateQuote>> Quote([FromQuery] Guid customerId, [FromQuery] Guid vehicleId,
        [FromQuery] Guid? routeId, [FromQuery] DateTime bookingDate, CancellationToken ct) =>
        await pricing.QuoteAsync(customerId, vehicleId, routeId, bookingDate, ct) is { } quote ? quote : NoContent();

    [Authorize(Policy = FleetPermissions.OperationalCosts)]
    [HttpGet("bookings/{tripId:guid}")]
    public async Task<ActionResult<TripPricingRecord>> Booking(Guid tripId, CancellationToken ct) =>
        await pricing.GetBookedPriceAsync(tripId, ct) is { } price ? price : NoContent();
}
