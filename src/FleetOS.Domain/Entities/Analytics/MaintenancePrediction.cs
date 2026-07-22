using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Domain.Entities.Analytics;

public class MaintenancePrediction : BaseEntity<Guid>
{
    public Guid TruckId { get; private set; }

    public DateTime PredictedServiceDate { get; private set; }

    public decimal RiskScore { get; private set; }

    public string PredictionReason { get; private set; }
        = string.Empty;

    public int EstimatedRemainingKm { get; private set; }

    public DateTime GeneratedAt { get; private set; }

    public Truck Truck { get; private set; } = null!;
}