using FleetOS.Application.Features.Dashboard.DTOs;

namespace FleetOS.Application.Repositories;

public interface IDashboardRepository
{
    Task<List<DashboardTruckStatusDto>> ListTruckStatusAsync(CancellationToken cancellationToken);

    Task<List<DashboardDriverStatusDto>> ListDriverStatusAsync(CancellationToken cancellationToken);

    Task<List<DashboardMonthlyProfitDto>> ListMonthlyProfitAsync(CancellationToken cancellationToken);

    Task<List<DashboardRevenueChartDto>> ListRevenueChartAsync(CancellationToken cancellationToken);

    Task<List<DashboardRecentTripDto>> ListRecentTripsAsync(CancellationToken cancellationToken);
}
