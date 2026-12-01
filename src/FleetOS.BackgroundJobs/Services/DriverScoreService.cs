using FleetOS.Application.Repositories;
using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Enums;

namespace FleetOS.BackgroundJobs.Services;

public sealed class DriverScoreService
    : IDriverScoreService
{
    private readonly IRepository<Driver> _drivers;
    private readonly ITripRepository _tripRepository;
    private readonly IRepository<DriverScore> _driverScores;
    private readonly IUnitOfWork _unitOfWork;

    public DriverScoreService(
        IRepository<Driver> drivers,
        ITripRepository tripRepository,
        IRepository<DriverScore> driverScores,
        IUnitOfWork unitOfWork)
    {
        _drivers = drivers;
        _tripRepository = tripRepository;
        _driverScores = driverScores;
        _unitOfWork = unitOfWork;
    }

    public async Task CalculateScoresAsync()
    {
        var drivers =
            await _drivers.ListAsync();

        foreach (var driver in drivers)
        {
            var trips =
                await _tripRepository.ListWithBreakdownsByDriverAsync(driver.Id);

            var tripsCompleted =
                trips.Count(x =>
                    x.TripStatus ==
                    TripStatusEnum.Completed);

            var revenueGenerated =
                trips.Sum(x =>
                    x.FreightAmount);

            var breakdownCount =
                trips.Sum(x =>
                    x.VehicleBreakdowns.Count);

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
                            x.ActualFuelLiters.GetValueOrDefault());
            }

            var score =
                CalculateScore(
                    tripsCompleted,
                    revenueGenerated,
                    breakdownCount,
                    fuelEfficiency);

            var existingScore =
                await _driverScores.FindAsync(x =>
                        x.DriverId ==
                        driver.Id);

            if (existingScore is null)
            {
                var driverScore =
                    new DriverScore(
                        driver.Id,
                        tripsCompleted,
                        revenueGenerated,
                        breakdownCount,
                        fuelEfficiency,
                        score,
                        "System");

                await _driverScores.AddAsync(driverScore);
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

        await _unitOfWork.SaveChangesAsync();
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
