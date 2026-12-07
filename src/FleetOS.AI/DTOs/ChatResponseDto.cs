using FleetOS.Application.Features.Dashboard.DTOs;

namespace FleetOS.AI.DTOs;

public sealed class ChatResponseDto
{
    public required string Answer { get; init; }
    public IReadOnlyList<DashboardMaintenancePredictionDto> MaintenancePredictions { get; init; } = [];
}
