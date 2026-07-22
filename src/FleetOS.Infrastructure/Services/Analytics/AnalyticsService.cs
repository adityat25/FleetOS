using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Features.Analytics.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Analytics;

public sealed class AnalyticsService
    : IAnalyticsService
{
    private readonly FleetDbContext _context;

    public AnalyticsService(
        FleetDbContext context)
    {
        _context = context;
    }

    public async Task<
        Result<
            IReadOnlyCollection<
                FuelConsumptionDto>>>
        GetFuelConsumptionAsync(
            CancellationToken cancellationToken)
    {
        var data =
            await _context.Trucks
                .AsNoTracking()
                .Select(
                    x =>
                        new FuelConsumptionDto
                        {
                            TruckId =
                                x.Id,

                            TruckNumber =
                                x.TruckNumber,

                            TotalDistanceKm =
                                x.Trips.Sum(
                                    y =>
                                        y.ActualDistanceKm),

                            TotalFuelLiters =
                                x.FuelEntries.Sum(
                                    y =>
                                        y.QuantityLiters)
                        })
                .ToListAsync(
                    cancellationToken);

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
            await _context.Trucks
                .AsNoTracking()
                .Select(
                    x =>
                        new FuelCostDto
                        {
                            TruckId =
                                x.Id,

                            TruckNumber =
                                x.TruckNumber,

                            TotalFuelCost =
                                x.FuelEntries.Sum(
                                    y =>
                                        y.TotalAmount),

                            FuelCostPerKm =
                                x.Trips.Sum(
                                    y =>
                                        y.ActualDistanceKm)
                                    == 0
                                ? 0
                                : x.FuelEntries.Sum(
                                        y =>
                                            y.TotalAmount)
                                  /
                                  x.Trips.Sum(
                                      y =>
                                          y.ActualDistanceKm)
                        })
                .ToListAsync(
                    cancellationToken);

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
            await _context.Trips
                .AsNoTracking()
                .Include(
                    x => x.Customer)
                .Include(
                    x => x.TripExpenses)
                .Select(
                    x =>
                        new TripProfitabilityDto
                        {
                            TripId =
                                x.Id,

                            TripNumber =
                                x.TripNumber,

                            CustomerName =
                                x.Customer.CustomerName,

                            Revenue =
                                x.FreightAmount,

                            Expense =
                                x.TripExpenses.Sum(
                                    y =>
                                        y.Amount),

                            Profit =
                                x.FreightAmount
                                -
                                x.TripExpenses.Sum(
                                    y =>
                                        y.Amount),

                            ProfitMargin =
                                x.FreightAmount == 0
                                    ? 0
                                    :
                                    (
                                        (
                                            x.FreightAmount
                                            -
                                            x.TripExpenses.Sum(
                                                y =>
                                                    y.Amount)
                                        )
                                        /
                                        x.FreightAmount
                                    )
                                    * 100
                        })
                .OrderByDescending(
                    x => x.Profit)
                .ToListAsync(
                    cancellationToken);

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
            await _context.Drivers
                .AsNoTracking()
                .Select(
                    x =>
                        new DriverScoreDto
                        {
                            DriverId =
                                x.Id,

                            DriverName =
                                x.DriverName,

                            CompletedTrips =
                                x.Trips.Count(
                                    y =>
                                        y.TripStatus
                                        ==
                                        TripStatusEnum.Completed),

                            BreakdownCount =
                                x.Trips
                                    .SelectMany(
                                        y =>
                                            y.TruckBreakdowns)
                                    .Count(),

                            TotalDistanceKm =
                                x.Trips.Sum(
                                    y =>
                                        y.ActualDistanceKm),

                            FuelEfficiency =
                                x.Trips.Sum(
                                    y =>
                                        y.ActualFuelLiters)
                                    == 0
                                ? 0
                                :
                                x.Trips.Sum(
                                    y =>
                                        y.ActualDistanceKm)
                                /
                                x.Trips.Sum(
                                    y =>
                                        y.ActualFuelLiters)
                        })
                .ToListAsync(
                    cancellationToken);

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
            await _context.Trucks
                .CountAsync(
                    x =>
                        !x.IsDeleted,
                    cancellationToken);

        var trucksOnTrip =
            await _context.Trucks
                .CountAsync(
                    x =>
                        x.TruckStatus
                        ==
                        TruckStatusEnum.OnTrip,
                    cancellationToken);

        var totalRevenue =
            await _context.Trips
                .Where(
                    x =>
                        !x.IsDeleted)
                .SumAsync(
                    x =>
                        (decimal?)
                        x.FreightAmount,
                    cancellationToken)
            ?? 0;

        var averageProfitMargin =
            await _context.Trips
                .Where(
                    x =>
                        !x.IsDeleted)
                .AverageAsync(
                    x =>
                        (decimal?)
                        (
                            x.FreightAmount == 0
                                ? 0
                                :
                                (
                                    (
                                        x.FreightAmount
                                        -
                                        x.TripExpenses.Sum(
                                            y =>
                                                y.Amount)
                                    )
                                    /
                                    x.FreightAmount
                                )
                                * 100
                        ),
                    cancellationToken)
            ?? 0;

        var totalDistance =
            await _context.Trips
                .Where(
                    x =>
                        !x.IsDeleted)
                .SumAsync(
                    x =>
                        (decimal?)
                        x.ActualDistanceKm,
                    cancellationToken)
            ?? 0;

        var totalFuel =
            await _context.Trips
                .Where(
                    x =>
                        !x.IsDeleted)
                .SumAsync(
                    x =>
                        (decimal?)
                        x.ActualFuelLiters,
                    cancellationToken)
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