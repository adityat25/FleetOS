using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Features.Analytics.Interfaces;
using FleetOS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Analytics;

[Route("api/analytics/vehicle-trip-comparison")]
[Authorize(Policy = FleetPermissions.Billing)]
public sealed class VehicleTripComparisonController(IVehicleTripComparison comparison) : BaseController
{
    [HttpGet]
    public async Task<ActionResult<VehicleTripComparisonDto>> Compare([FromQuery] DateOnly? from,
        [FromQuery] DateOnly? until, [FromQuery] Guid? vehicleId, [FromQuery] VehicleTypeEnum? vehicleType,
        CancellationToken ct)
    {
        var period = from.HasValue && until.HasValue ? new BookingPeriod(from.Value, until.Value) : comparison.PreviousMonth;
        if (from.HasValue != until.HasValue || !comparison.IsValid(period))
            return BadRequest(new { message = "Provide both dates for a booking period of 1 to 366 days. The end date is exclusive." });
        return await comparison.ReadAsync(new(period, vehicleId, vehicleType), ct);
    }
}
