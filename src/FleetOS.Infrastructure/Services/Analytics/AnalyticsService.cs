using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Features.Analytics.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Analytics;

public sealed class AnalyticsService
    : IAnalyticsService
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly IRepository<Vehicle> _vehicles;

    public AnalyticsService(
        IAnalyticsRepository analyticsRepository,
        IRepository<Vehicle> vehicles)
    {
        _analyticsRepository = analyticsRepository;
        _vehicles = vehicles;
    }

    public async Task<
        Result<
            IReadOnlyCollection<
                FuelConsumptionDto>>>
        GetFuelConsumptionAsync(
            CancellationToken cancellationToken)
    {
        var data =
            await _analyticsRepository.ListFuelConsumptionAsync(cancellationToken);

        foreach (var item in data)
        {
            item.MileageKmPerLiter =
                item.TotalFuelLiters == 0
                    ? 0
                    : item.TotalDistanceKm /
                      item.TotalFuelLiters;
        }

        return Result<
            IReadOnlyCollection<
                FuelConsumptionDto>>
            .Ok(data);
    }

    public async Task<
        Result<
            IReadOnlyCollection<
                FuelCostDto>>>
        GetFuelCostAsync(
            CancellationToken cancellationToken)
    {
        var data =
            await _analyticsRepository.ListFuelCostsAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                FuelCostDto>>
            .Ok(data);
    }

    public async Task<
        Result<
            IReadOnlyCollection<
                TripProfitabilityDto>>>
        GetTripProfitabilityAsync(
            CancellationToken cancellationToken)
    {
        var data =
            await _analyticsRepository.ListTripProfitabilityAsync(cancellationToken);

        return Result<
            IReadOnlyCollection<
                TripProfitabilityDto>>
            .Ok(data);
    }

    public async Task<
        Result<
            IReadOnlyCollection<
                DriverScoreDto>>>
        GetDriverScoresAsync(
            CancellationToken cancellationToken)
    {
        var data =
            await _analyticsRepository.ListDriverScoresAsync(cancellationToken);

        foreach (var driver in data)
        {
            driver.Score =
                (driver.CompletedTrips * 10)
                +
                (driver.FuelEfficiency.GetValueOrDefault() * 2)
                -
                (driver.BreakdownCount * 5);
        }

        return Result<
            IReadOnlyCollection<
                DriverScoreDto>>
            .Ok(data);
    }

    public async Task<
        Result<FleetKpiDto>>
        GetFleetKpisAsync(
            CancellationToken cancellationToken)
    {
        var totalVehicles =
            await _vehicles.CountAsync(
                    x =>
                        !x.IsDeleted,
                    cancellationToken);

        var vehiclesOnTrip =
            await _vehicles.CountAsync(
                    x =>
                        x.VehicleStatus
                        ==
                        VehicleStatusEnum.OnTrip,
                    cancellationToken);

        var totalRevenue =
            await _analyticsRepository.SumTripRevenueAsync(cancellationToken)
            ?? 0;

        var averageProfitMargin =
            await _analyticsRepository.AverageTripProfitMarginAsync(cancellationToken)
            ?? 0;

        var totalDistance =
            await _analyticsRepository.SumTripDistanceAsync(cancellationToken)
            ?? 0;

        var totalFuel =
            await _analyticsRepository.SumTripFuelAsync(cancellationToken)
            ?? 0;

        var dto =
            new FleetKpiDto
            {
                FleetUtilizationPercentage =
                    totalVehicles == 0
                        ? 0
                        :
                        (
                            decimal)
                            vehiclesOnTrip
                            /
                            totalVehicles
                            * 100,

                RevenuePerVehicle =
                    totalVehicles == 0
                        ? 0
                        :
                        totalRevenue
                        /
                        totalVehicles,

                AverageProfitMargin =
                    averageProfitMargin,

                AverageMileage =
                    totalFuel == 0
                        ? null
                        :
                        totalDistance
                        /
                        totalFuel
            };

        return Result<FleetKpiDto>
            .Ok(dto);
    }
}
