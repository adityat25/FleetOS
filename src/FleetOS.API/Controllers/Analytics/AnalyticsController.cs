using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Features.Analytics.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Analytics;

public sealed class AnalyticsController
    : BaseController
{
    private readonly
        IAnalyticsService
        _service;

    public AnalyticsController(
        IAnalyticsService service)
    {
        _service = service;
    }

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    [HttpGet("fuel-consumption")]
    public async Task<IActionResult>
        FuelConsumption(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetFuelConsumptionAsync(
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.Billing)]
    [HttpGet("fuel-cost")]
    public async Task<IActionResult>
        FuelCost(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetFuelCostAsync(
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.Billing)]
    [HttpGet("trip-profitability")]
    public async Task<IActionResult>
        TripProfitability(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetTripProfitabilityAsync(
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    [HttpGet("driver-scores")]
    public async Task<IActionResult>
        DriverScores(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetDriverScoresAsync(
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.Billing)]
    [HttpGet("fleet-kpis")]
    public async Task<IActionResult>
        FleetKpis(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetFleetKpisAsync(
                    cancellationToken));
    }
}