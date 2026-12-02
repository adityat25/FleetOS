using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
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

    [Authorize(Policy = FleetPermissions.OperationsRead)]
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

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    [HttpGet("vehicle-status")]
    public async Task<IActionResult>
        VehicleStatus(
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetVehicleStatusAsync(
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsRead)]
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
    [Authorize(Policy = FleetPermissions.Billing)]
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

    [Authorize(Policy = FleetPermissions.Billing)]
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

    [Authorize(Policy = FleetPermissions.OperationsRead)]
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

    [Authorize(Policy = FleetPermissions.MaintenancePredictions)]
    [HttpGet("maintenance-predictions")]
    public async Task<IActionResult> MaintenancePredictions(
        [FromQuery] PagedRequest request, CancellationToken cancellationToken) =>
        HandleResponse(await _service.GetMaintenancePredictionsAsync(request, cancellationToken));
}
