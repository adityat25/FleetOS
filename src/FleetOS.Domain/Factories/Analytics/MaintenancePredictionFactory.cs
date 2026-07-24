using FleetOS.Domain.Entities.Analytics;

namespace FleetOS.Domain.Factories.Analytics;

public static class MaintenancePredictionFactory
{
    public static MaintenancePrediction Create(
        Guid truckId,
        DateTime predictedServiceDate,
        decimal riskScore,
        string predictionReason,
        int estimatedRemainingKm,
        string? createdBy)
    {
        return new MaintenancePrediction(
            truckId,
            predictedServiceDate,
            riskScore,
            predictionReason,
            estimatedRemainingKm,
            createdBy);
    }
}