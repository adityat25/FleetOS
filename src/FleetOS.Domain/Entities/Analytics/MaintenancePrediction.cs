using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Domain.Entities.Analytics;

public class MaintenancePrediction : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }
    public DateTime? PredictedServiceDate { get; private set; }
    public decimal? RiskScore { get; private set; }
    public string PredictionReason { get; private set; } = string.Empty;
    public int? EstimatedRemainingKm { get; private set; }
    public DateTime GeneratedAt { get; private set; }
    public DateTime? InputsCapturedAt { get; private set; }
    public Vehicle Vehicle { get; private set; } = null!;

    public MaintenancePrediction(
        Guid vehicleId,
        DateTime? predictedServiceDate,
        decimal? riskScore,
        string predictionReason,
        int? estimatedRemainingKm,
        string? createdBy,
        DateTime? inputsCapturedAt = null)
    {
        Id = Guid.NewGuid();
        VehicleId = vehicleId;
        Apply(predictedServiceDate, riskScore, predictionReason, estimatedRemainingKm, inputsCapturedAt);
        SetCreated(createdBy);
    }

    public void UpdatePrediction(
        DateTime? predictedServiceDate,
        decimal? riskScore,
        string predictionReason,
        int? estimatedRemainingKm,
        string? updatedBy,
        DateTime inputsCapturedAt)
    {
        Apply(predictedServiceDate, riskScore, predictionReason, estimatedRemainingKm, inputsCapturedAt);
        SetUpdated(updatedBy);
    }

    private void Apply(
        DateTime? predictedServiceDate,
        decimal? riskScore,
        string predictionReason,
        int? estimatedRemainingKm,
        DateTime? inputsCapturedAt)
    {
        PredictedServiceDate = predictedServiceDate;
        RiskScore = riskScore;
        PredictionReason = predictionReason;
        EstimatedRemainingKm = estimatedRemainingKm;
        GeneratedAt = DateTime.UtcNow;
        InputsCapturedAt = inputsCapturedAt;
    }
}
