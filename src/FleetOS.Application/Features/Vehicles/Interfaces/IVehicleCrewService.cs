using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IVehicleCrewService
{
    Task<VehicleCrewRosterDto?> GetRosterAsync(Guid vehicleId, bool includeAvailableMembers, CancellationToken ct);
    Task<Result<Guid>> AssignAsync(Guid vehicleId, AssignVehicleCrewRequest request, string actor, CancellationToken ct);
    Task<Result> RecordDutyAsync(Guid vehicleId, Guid assignmentId, RecordCrewDutyRequest request, string actor, CancellationToken ct);
    Task<Result> RemoveDutyAsync(Guid vehicleId, Guid dutyId, string actor, CancellationToken ct);
    Task<Result> ReleaseAsync(Guid vehicleId, Guid assignmentId, ReleaseVehicleCrewRequest request, string actor, CancellationToken ct);
}
