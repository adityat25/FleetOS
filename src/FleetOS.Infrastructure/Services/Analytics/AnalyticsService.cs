using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Features.Analytics.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Analytics;

public sealed class AnalyticsService
    : IAnalyticsService
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly IRepository<Truck> _trucks;

    public AnalyticsService(
        IAnalyticsRepository analyticsRepository,
        IRepository<Truck> trucks)
    {
        _analyticsRepository = analyticsRepository;
        _trucks = trucks;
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
                (driver.FuelEfficiency * 2)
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
        var totalTrucks =
            await _trucks.CountAsync(
                    x =>
                        !x.IsDeleted,
                    cancellationToken);

        var trucksOnTrip =
            await _trucks.CountAsync(
                    x =>
                        x.TruckStatus
                        ==
                        TruckStatusEnum.OnTrip,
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
                    totalTrucks == 0
                        ? 0
                        :
                        (
                            decimal)
                            trucksOnTrip
                            /
                            totalTrucks
                            * 100,

                RevenuePerTruck =
                    totalTrucks == 0
                        ? 0
                        :
                        totalRevenue
                        /
                        totalTrucks,

                AverageProfitMargin =
                    averageProfitMargin,

                AverageMileage =
                    totalFuel == 0
                        ? 0
                        :
                        totalDistance
                        /
                        totalFuel
            };

        return Result<FleetKpiDto>
            .Ok(dto);
    }
}