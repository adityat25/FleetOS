using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Enums;
using FleetOS.Domain.Factories;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.BackgroundJobs.Services;

public class FuelAnalyticsService
    : IFuelAnalyticsService
{
    private readonly FleetDbContext _context;
    private readonly ILogger<FuelAnalyticsService> _logger;

    public FuelAnalyticsService(
        FleetDbContext context,
        ILogger<FuelAnalyticsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task GenerateAnalyticsAsync()
    {
        var currentYear =
            DateTime.UtcNow.Year;

        var currentMonth =
            DateTime.UtcNow.Month;

        var trucks =
            await _context.Trucks
                .AsNoTracking()
                .ToListAsync();

        foreach (var truck in trucks)
        {
            var analyticsExists =
                await _context.FuelAnalytics
                    .AnyAsync(x =>
                        x.TruckId == truck.Id &&
                        x.Year == currentYear &&
                        x.Month == currentMonth);

            if (analyticsExists)
            {
                continue;
            }

            var trips =
                await _context.Trips
                    .Where(x =>
                        x.TruckId == truck.Id &&
                        x.TripStatus ==
                            TripStatusEnum.Completed &&
                        x.ActualStartDate.HasValue &&
                        x.ActualStartDate.Value.Year ==
                            currentYear &&
                        x.ActualStartDate.Value.Month ==
                            currentMonth)
                    .ToListAsync();

            if (!trips.Any())
            {
                continue;
            }

            var totalDistance =
                trips.Sum(x =>
                    x.ActualDistanceKm);

            var actualFuel =
                trips.Sum(x =>
                    x.ActualFuelLiters);

            var expectedFuel =
                trips.Sum(x =>
                    x.ExpectedFuelLiters);

            decimal mileage = 0;

            if (actualFuel > 0)
            {
                mileage =
                    totalDistance /
                    actualFuel;
            }

            decimal efficiency = 0;

            if (actualFuel > 0 &&
                expectedFuel > 0)
            {
                efficiency =
                    (expectedFuel /
                     actualFuel) * 100;
            }

            var analytics =
                FuelAnalyticsFactory.Create(
                    truck.Id,
                    currentYear,
                    currentMonth,
                    totalDistance,
                    expectedFuel,
                    actualFuel,
                    mileage,
                    efficiency);

            await _context.FuelAnalytics
                .AddAsync(analytics);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Fuel analytics generated successfully.");
    }
}