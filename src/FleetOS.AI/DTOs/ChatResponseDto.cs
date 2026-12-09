using FleetOS.Application.Features.Dashboard.DTOs;
using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Vehicles.DTOs;

namespace FleetOS.AI.DTOs;

public sealed class ChatResponseDto
{
    public required string Answer { get; init; }
    public IReadOnlyList<DashboardMaintenancePredictionDto> MaintenancePredictions { get; init; } = [];
    public IReadOnlyList<ServicePredictionDto> ScheduledMaintenance { get; init; } = [];
    public VehicleTripComparisonDto? TripComparison { get; init; }
    public CashForecastFacts? CashForecast { get; init; }
    public TripBillingReconciliation? BillingReconciliation { get; init; }
    public CopilotAdjustmentStatus? AdjustmentStatus { get; init; }
    public string? ContextToken { get; init; }
    public string? ExplanationStatus { get; init; }
}
