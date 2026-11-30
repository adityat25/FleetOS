using FleetOS.Application.Repositories;
using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Entities.Analytics;

namespace FleetOS.BackgroundJobs.Services;

public sealed class MaintenancePredictionService
    : IMaintenancePredictionService
{
    private readonly ITruckRepository _truckRepository;
    private readonly IRepository<MaintenancePrediction> _maintenancePredictions;
    private readonly IUnitOfWork _unitOfWork;

    private const int ServiceIntervalKm = 10000;
    private const int AvgDailyKm = 250;

    public MaintenancePredictionService(
        ITruckRepository truckRepository,
        IRepository<MaintenancePrediction> maintenancePredictions,
        IUnitOfWork unitOfWork)
    {
        _truckRepository = truckRepository;
        _maintenancePredictions = maintenancePredictions;
        _unitOfWork = unitOfWork;
    }

    public async Task GeneratePredictionsAsync()
    {
        var trucks = await _truckRepository.ListWithMaintenanceHistoryAsync();

        foreach (var truck in trucks)
        {
            var latestOdometer =
                truck.OdometerHistories
                    .OrderByDescending(x => x.ReadingDate)
                    .FirstOrDefault();

            if (latestOdometer is null)
            {
                continue;
            }

            var currentKm =
                latestOdometer.OdometerReading;

            var latestService =
                truck.ServiceHistories
                    .OrderByDescending(x => x.ServiceDate)
                    .FirstOrDefault();

            int remainingKm;
            decimal riskScore;
            var reasons = new List<string>();

            if (latestService is null)
            {
                remainingKm = 0;
                riskScore = 90;

                reasons.Add(
                    "No service history available.");
            }
            else
            {
                var serviceKm =
    latestService
        .TruckOdometerHistory?
        .OdometerReading
    ?? 0;

                var kmSinceLastService =
                    currentKm
                    - serviceKm;

                remainingKm =
                    Math.Max(
                        ServiceIntervalKm
                        - (int)kmSinceLastService,
                        0);

                riskScore =
                    CalculateRiskScore(
                        remainingKm);

                if (remainingKm <= 1000)
                {
                    reasons.Add(
                        "Service interval exceeded.");
                }
                else if (remainingKm <= 3000)
                {
                    reasons.Add(
                        "Approaching service interval.");
                }
            }

            var recentBreakdowns =
                truck.TruckBreakdowns
                    .Count(x =>
                        x.CreatedAt >=
                        DateTime.UtcNow.AddMonths(-6));

            if (recentBreakdowns > 0)
            {
                riskScore += recentBreakdowns * 10;

                reasons.Add(
                    $"{recentBreakdowns} breakdown(s) occurred in last 6 months.");
            }

            riskScore =
                Math.Min(
                    riskScore,
                    100);

            var predictedServiceDate =
                EstimateServiceDate(
                    remainingKm);

            var predictionReason =
                string.Join(
                    Environment.NewLine,
                    reasons);

            var existingPrediction =
                await _maintenancePredictions.FindAsync(x =>
                        x.TruckId == truck.Id);

            if (existingPrediction is null)
            {
                var prediction =
                    new MaintenancePrediction(
                        truck.Id,
                        predictedServiceDate,
                        riskScore,
                        predictionReason,
                        remainingKm,
                        "System");

                await _maintenancePredictions.AddAsync(prediction);
            }
            else
            {
                existingPrediction
                    .UpdatePrediction(
                        predictedServiceDate,
                        riskScore,
                        predictionReason,
                        remainingKm,
                        "System");
            }
        }

        await _unitOfWork.SaveChangesAsync();
    }

    private static decimal CalculateRiskScore(
        int remainingKm)
    {
        if (remainingKm <= 1000)
        {
            return 90;
        }

        if (remainingKm <= 3000)
        {
            return 70;
        }

        if (remainingKm <= 5000)
        {
            return 50;
        }

        return 20;
    }

    private static DateTime EstimateServiceDate(
        int remainingKm)
    {
        var remainingDays =
            remainingKm <= 0
                ? 0
                : remainingKm / AvgDailyKm;

        return DateTime.UtcNow
            .AddDays(remainingDays);
    }
}