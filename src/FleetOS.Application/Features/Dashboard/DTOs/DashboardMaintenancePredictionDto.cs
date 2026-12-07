namespace FleetOS.Application.Features.Dashboard.DTOs;

public sealed class DashboardMaintenancePredictionDto
{
    public Guid VehicleId { get; init; }
    public required string VehicleNumber { get; init; }
    public DateTime? PredictedServiceDate { get; init; }
    public decimal? RiskScore { get; init; }
    public required string PredictionReason { get; init; }
    public int? EstimatedRemainingKm { get; init; }
    public DateTime? OdometerReadingDate { get; init; }
    public DateTime GeneratedAt { get; init; }
    public bool IsStale { get; init; }
}
