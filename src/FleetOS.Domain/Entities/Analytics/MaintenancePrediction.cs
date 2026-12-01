using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Domain.Entities.Analytics;

public class MaintenancePrediction : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }

    public DateTime PredictedServiceDate { get; private set; }

    public decimal RiskScore { get; private set; }

    public string PredictionReason { get; private set; }
        = string.Empty;

    public int EstimatedRemainingKm { get; private set; }

    public DateTime GeneratedAt { get; private set; }

    public Vehicle Vehicle { get; private set; } = null!;
    public MaintenancePrediction(
        Guid vehicleId,
        DateTime predictedServiceDate,
        decimal riskScore,
        string predictionReason,
        int estimatedRemainingKm,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        VehicleId =
            vehicleId;

        PredictedServiceDate =
            predictedServiceDate;

        RiskScore =
            riskScore;

        PredictionReason =
            predictionReason;

        EstimatedRemainingKm =
            estimatedRemainingKm;

        GeneratedAt =
            DateTime.UtcNow;

        SetCreated(createdBy);
    }
    public void UpdatePrediction(
    DateTime predictedServiceDate,
    decimal riskScore,
    string predictionReason,
    int estimatedRemainingKm,
    string? updatedBy)
    {
        PredictedServiceDate =
            predictedServiceDate;

        RiskScore =
            riskScore;

        PredictionReason =
            predictionReason;

        EstimatedRemainingKm =
            estimatedRemainingKm;

        GeneratedAt =
            DateTime.UtcNow;

        SetUpdated(updatedBy);
    }
}