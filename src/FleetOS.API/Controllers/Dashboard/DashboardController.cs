using FleetOS.API.Common;
using FleetOS.Application.Features.Dashboard.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Dashboard;

public sealed class DashboardController
    : BaseController
{
    private readonly
        IDashboardService
        _service;

    public DashboardController(
        IDashboardService service)
    {
        _service =
            service;
    }

    [HttpGet("summary")]
    public async Task<IActionResult>
        Summary(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetSummaryAsync(
                    cancellationToken));
    }

    [HttpGet("truck-status")]
    public async Task<IActionResult>
        TruckStatus(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetTruckStatusAsync(
                    cancellationToken));
    }

    [HttpGet("driver-status")]
    public async Task<IActionResult>
        DriverStatus(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetDriverStatusAsync(
                    cancellationToken));
    }
    [HttpGet("monthly-profit")]
    public async Task<IActionResult>
    MonthlyProfit(
        CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetMonthlyProfitAsync(
                    cancellationToken));
    }

    [HttpGet("revenue-chart")]
    public async Task<IActionResult>
        RevenueChart(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetRevenueChartAsync(
                    cancellationToken));
    }

    [HttpGet("recent-trips")]
    public async Task<IActionResult>
        RecentTrips(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetRecentTripsAsync(
                    cancellationToken));
    }
}