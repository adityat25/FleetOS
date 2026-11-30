using FleetOS.Application.Repositories;
using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.BackgroundJobs.Services;

public class FuelAnalyticsService
    : IFuelAnalyticsService
{
    private readonly IRepository<Truck> _trucks;
    private readonly IRepository<FuelAnalytics> _fuelAnalytics;
    private readonly ITripRepository _tripRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<FuelAnalyticsService> _logger;

    public FuelAnalyticsService(
        IRepository<Truck> trucks,
        IRepository<FuelAnalytics> fuelAnalytics,
        ITripRepository tripRepository,
        IUnitOfWork unitOfWork,
        ILogger<FuelAnalyticsService> logger)
    {
        _trucks = trucks;
        _fuelAnalytics = fuelAnalytics;
        _tripRepository = tripRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task GenerateAnalyticsAsync()
    {
        var currentYear =
            DateTime.UtcNow.Year;

        var currentMonth =
            DateTime.UtcNow.Month;

        var trucks =
            await _trucks.ListReadOnlyAsync();

        foreach (var truck in trucks)
        {
            var analyticsExists =
                await _fuelAnalytics.ExistsAsync(x =>
                    x.TruckId == truck.Id &&
                    x.Year == currentYear &&
                    x.Month == currentMonth);

            if (analyticsExists)
            {
                continue;
            }

            var trips =
                await _tripRepository.ListCompletedForTruckMonthAsync(truck.Id, currentYear, currentMonth);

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

            var analytics = new FuelAnalytics(
                truck.Id,
                currentYear,
                currentMonth,
                totalDistance,
                expectedFuel,
                actualFuel,
                mileage,
                efficiency,
                "System");

            await _fuelAnalytics.AddAsync(analytics);
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "Fuel analytics generated successfully.");
    }
}