using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Factories.Analytics;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.BackgroundJobs.Services;

public sealed class DriverScoreService
    : IDriverScoreService
{
    private readonly FleetDbContext _context;

    public DriverScoreService(
        FleetDbContext context)
    {
        _context = context;
    }

    public async Task CalculateScoresAsync()
    {
        var drivers =
            await _context.Drivers
                .ToListAsync();

        foreach (var driver in drivers)
        {
            var trips =
                await _context.Trips
                    .Include(x =>
                        x.TruckBreakdowns)
                    .Where(x =>
                        x.DriverId ==
                        driver.Id)
                    .ToListAsync();

            var tripsCompleted =
                trips.Count(x =>
                    x.TripStatus ==
                    TripStatusEnum.Completed);

            var revenueGenerated =
                trips.Sum(x =>
                    x.FreightAmount);

            var breakdownCount =
                trips.Sum(x =>
                    x.TruckBreakdowns.Count);

            decimal fuelEfficiency = 0;

            var mileageTrips =
                trips
                    .Where(x =>
                        x.ActualFuelLiters > 0)
                    .ToList();

            if (mileageTrips.Any())
            {
                fuelEfficiency =
                    mileageTrips
                        .Average(x =>
                            x.ActualDistanceKm /
                            x.ActualFuelLiters);
            }

            var score =
                CalculateScore(
                    tripsCompleted,
                    revenueGenerated,
                    breakdownCount,
                    fuelEfficiency);

            var existingScore =
                await _context.DriverScores
                    .FirstOrDefaultAsync(x =>
                        x.DriverId ==
                        driver.Id);

            if (existingScore is null)
            {
                var driverScore =
                    DriverScoreFactory.Create(
                        driver.Id,
                        tripsCompleted,
                        revenueGenerated,
                        breakdownCount,
                        fuelEfficiency,
                        score,
                        "System");

                _context.DriverScores
                    .Add(driverScore);
            }
            else
            {
                existingScore.UpdateScore(
                    tripsCompleted,
                    revenueGenerated,
                    breakdownCount,
                    fuelEfficiency,
                    score,
                    "System");
            }
        }

        await _context.SaveChangesAsync();
    }

    private static decimal CalculateScore(
        int tripsCompleted,
        decimal revenue,
        int breakdowns,
        decimal fuelEfficiency)
    {
        decimal score = 0;

        // Completed Trips Weight
        score += tripsCompleted * 2;

        // Revenue Weight
        score += revenue / 10000;

        // Fuel Efficiency Weight
        score += fuelEfficiency * 5;

        // Breakdown Penalty
        score -= breakdowns * 15;

        score = Math.Max(
            0,
            Math.Min(
                100,
                score));

        return Math.Round(
            score,
            2);
    }
}