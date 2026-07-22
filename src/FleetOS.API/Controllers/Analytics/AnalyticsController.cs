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