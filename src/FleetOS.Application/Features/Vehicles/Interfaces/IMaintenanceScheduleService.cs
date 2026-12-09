using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IMaintenanceScheduleService
{
    Task<List<VehicleTypeLookup>> GetTypesAsync(int? includeId, CancellationToken ct);
    Task<List<MaintenanceTemplateDto>> GetTemplatesAsync(CancellationToken ct);
    Task<Result<Guid>> SaveDraftAsync(Guid? id, MaintenanceTemplateInput input, string actor, CancellationToken ct);
    Task<Result> ChangePublicationAsync(Guid id, Guid revision, bool publish, string actor, CancellationToken ct);
    Task<MaintenanceConfigurationDto?> GetConfigurationAsync(Guid id, CancellationToken ct);
    Task<Result> AssignAsync(Guid id, MaintenanceAssignmentInput input, string actor, CancellationToken ct);
    Task<Result> SetOverrideAsync(Guid id, ServiceTypeEnum service, MaintenanceOverrideUpdate input, string actor, CancellationToken ct);
    Task<List<ServicePredictionDto>> GetOverviewAsync(int take, bool currentOnly, CancellationToken ct);
    Task<VehicleMaintenanceStatusDto?> GetStatusAsync(Guid id, CancellationToken ct);
    Task<List<Guid>> ResolveExactVehicleAsync(string reference, CancellationToken ct);
    Task RefreshAsync(bool pendingOnly, CancellationToken ct);
}
