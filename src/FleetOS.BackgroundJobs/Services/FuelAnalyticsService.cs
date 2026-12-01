using FleetOS.Application.Repositories;
using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.BackgroundJobs.Services;

public class FuelAnalyticsService
    : IFuelAnalyticsService
{
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IRepository<FuelAnalytics> _fuelAnalytics;
    private readonly ITripRepository _tripRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<FuelAnalyticsService> _logger;

    public FuelAnalyticsService(
        IRepository<Vehicle> vehicles,
        IRepository<FuelAnalytics> fuelAnalytics,
        ITripRepository tripRepository,
        IUnitOfWork unitOfWork,
        ILogger<FuelAnalyticsService> logger)
    {
        _vehicles = vehicles;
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

        var vehicles =
            await _vehicles.ListReadOnlyAsync();

        foreach (var vehicle in vehicles.Where(vehicle => vehicle.UsesFuel))
        {
            var analyticsExists =
                await _fuelAnalytics.ExistsAsync(x =>
                    x.VehicleId == vehicle.Id &&
                    x.Year == currentYear &&
                    x.Month == currentMonth);

            if (analyticsExists)
            {
                continue;
            }

            var trips =
                await _tripRepository.ListCompletedForVehicleMonthAsync(vehicle.Id, currentYear, currentMonth);

            var measuredTrips = trips.Where(trip => trip.ActualFuelLiters > 0).ToList();
            if (measuredTrips.Count == 0)
            {
                continue;
            }

            var totalDistance =
                measuredTrips.Sum(x =>
                    x.ActualDistanceKm);

            var actualFuel =
                measuredTrips.Sum(x =>
                    x.ActualFuelLiters.GetValueOrDefault());

            var expectedFuel =
                measuredTrips.Sum(x =>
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
                vehicle.Id,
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
