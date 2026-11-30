using FleetOS.Application.Features.Dashboard.DTOs;
using FleetOS.Application.Features.Dashboard.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Dashboard;

public sealed class DashboardService
    : IDashboardService
{
    private readonly IRepository<Truck> _trucks;
    private readonly IRepository<Driver> _drivers;
    private readonly IRepository<Trip> _trips;
    private readonly IDashboardRepository _dashboardRepository;

    public DashboardService(
        IRepository<Truck> trucks,
        IRepository<Driver> drivers,
        IRepository<Trip> trips,
        IDashboardRepository dashboardRepository)
    {
        _trucks = trucks;
        _drivers = drivers;
        _trips = trips;
        _dashboardRepository = dashboardRepository;
    }

    public async Task<Result<DashboardSummaryDto>>
    GetSummaryAsync(
        CancellationToken cancellationToken)
    {
        var dto =
            new DashboardSummaryDto
            {
                Fleet =
                    new DashboardFleetSummaryDto
                    {
                        TotalTrucks =
                            await _trucks.CountAsync(
                                    x => !x.IsDeleted,
                                    cancellationToken),

                        AvailableTrucks =
                            await _trucks.CountAsync(
                                    x =>
                                        x.TruckStatus ==
                                        TruckStatusEnum.Available,
                                    cancellationToken),

                        TrucksOnTrip =
                            await _trucks.CountAsync(
                                    x =>
                                        x.TruckStatus ==
                                        TruckStatusEnum.OnTrip,
                                    cancellationToken),

                        BreakdownTrucks =
                            await _trucks.CountAsync(
                                    x =>
                                        x.TruckStatus ==
                                        TruckStatusEnum.Breakdown,
                                    cancellationToken)
                    },

                Drivers =
                    new DashboardDriverSummaryDto
                    {
                        TotalDrivers =
                            await _drivers.CountAsync(
                                    x => !x.IsDeleted,
                                    cancellationToken),

                        AvailableDrivers =
                            await _drivers.CountAsync(
                                    x =>
                                        x.DriverStatus ==
                                        DriverStatusEnum.Available,
                                    cancellationToken),

                        DriversOnTrip =
                            await _drivers.CountAsync(
                                    x =>
                                        x.DriverStatus ==
                                        DriverStatusEnum.OnTrip,
                                    cancellationToken)
                    },

                Trips =
                    new DashboardTripSummaryDto
                    {
                        TripsThisMonth =
                        await _trips.CountAsync(
                                x =>
                                    x.BookingDate.Month ==
                                        DateTime.UtcNow.Month
                                    &&
                                    x.BookingDate.Year ==
                                        DateTime.UtcNow.Year,
                                cancellationToken)
                    }
            };

        return Result<DashboardSummaryDto>
            .Ok(dto);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardTruckStatusDto>>>
    GetTruckStatusAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _dashboardRepository.ListTruckStatusAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardTruckStatusDto>>
            .Ok(data);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardDriverStatusDto>>>
    GetDriverStatusAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _dashboardRepository.ListDriverStatusAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardDriverStatusDto>>
            .Ok(data);
    }
    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardMonthlyProfitDto>>>
    GetMonthlyProfitAsync(
        CancellationToken cancellationToken)
    {
        var revenue =
            await _dashboardRepository.ListMonthlyProfitAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardMonthlyProfitDto>>
            .Ok(revenue);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardRevenueChartDto>>>
    GetRevenueChartAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _dashboardRepository.ListRevenueChartAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardRevenueChartDto>>
            .Ok(data);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardRecentTripDto>>>
    GetRecentTripsAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _dashboardRepository.ListRecentTripsAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardRecentTripDto>>
            .Ok(data);
    }
}
