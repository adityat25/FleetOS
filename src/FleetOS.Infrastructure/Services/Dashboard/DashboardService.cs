using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Dashboard.DTOs;
using FleetOS.Application.Features.Dashboard.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Dashboard;

public sealed class DashboardService
    : IDashboardService
{
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IRepository<Driver> _drivers;
    private readonly IRepository<Trip> _trips;
    private readonly IDashboardRepository _dashboardRepository;

    public DashboardService(
        IRepository<Vehicle> vehicles,
        IRepository<Driver> drivers,
        IRepository<Trip> trips,
        IDashboardRepository dashboardRepository)
    {
        _vehicles = vehicles;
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
                        TotalVehicles =
                            await _vehicles.CountAsync(
                                    x => !x.IsDeleted,
                                    cancellationToken),

                        AvailableVehicles =
                            await _vehicles.CountAsync(
                                    x =>
                                        x.VehicleStatus ==
                                        VehicleStatusEnum.Available,
                                    cancellationToken),

                        VehiclesOnTrip =
                            await _vehicles.CountAsync(
                                    x =>
                                        x.VehicleStatus ==
                                        VehicleStatusEnum.OnTrip,
                                    cancellationToken),

                        BreakdownVehicles =
                            await _vehicles.CountAsync(
                                    x =>
                                        x.VehicleStatus ==
                                        VehicleStatusEnum.Breakdown,
                                    cancellationToken),

                        MaintenanceVehicles =
                            await _vehicles.CountAsync(x => x.VehicleStatus == VehicleStatusEnum.UnderMaintenance, cancellationToken)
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
            DashboardVehicleStatusDto>>>
    GetVehicleStatusAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _dashboardRepository.ListVehicleStatusAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardVehicleStatusDto>>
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

    public async Task<Result<PagedResult<DashboardMaintenancePredictionDto>>> GetMaintenancePredictionsAsync(
        PagedRequest request, CancellationToken cancellationToken)
    {
        if (request.PageNumber < 1 || request.PageSize < 1 || (long)(request.PageNumber - 1) * request.PageSize > int.MaxValue)
            return Result<PagedResult<DashboardMaintenancePredictionDto>>.Failure("Page number or size is out of range.");

        var predictions = await _dashboardRepository.ListMaintenancePredictionsAsync(request, cancellationToken);
        return Result<PagedResult<DashboardMaintenancePredictionDto>>.Ok(predictions);
    }
}
