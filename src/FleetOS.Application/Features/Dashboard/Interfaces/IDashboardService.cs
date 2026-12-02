using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Dashboard.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Dashboard.Interfaces;

public interface IDashboardService
{
    Task<Result<DashboardSummaryDto>>
        GetSummaryAsync(
            CancellationToken cancellationToken);

    Task<Result<
        IReadOnlyCollection<
            DashboardVehicleStatusDto>>>
        GetVehicleStatusAsync(
            CancellationToken cancellationToken);

    Task<Result<
        IReadOnlyCollection<
            DashboardDriverStatusDto>>>
        GetDriverStatusAsync(
            CancellationToken cancellationToken);

    Task<Result<
        IReadOnlyCollection<
            DashboardMonthlyProfitDto>>>
        GetMonthlyProfitAsync(
            CancellationToken cancellationToken);

    Task<Result<
        IReadOnlyCollection<
            DashboardRevenueChartDto>>>
        GetRevenueChartAsync(
            CancellationToken cancellationToken);

    Task<Result<
        IReadOnlyCollection<
            DashboardRecentTripDto>>>
        GetRecentTripsAsync(
            CancellationToken cancellationToken);

    Task<Result<PagedResult<DashboardMaintenancePredictionDto>>> GetMaintenancePredictionsAsync(
        PagedRequest request, CancellationToken cancellationToken);
}
