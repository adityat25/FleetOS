using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;

[Route("api/vehicles/{vehicleId:guid}/crew")]
public sealed class VehicleCrewController(IVehicleCrewService service, IAuthorizationService authorization) : BaseController
{
    private string Actor => User.Identity?.Name ?? "Staff";

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    [HttpGet]
    public async Task<ActionResult<VehicleCrewRosterDto>> Get(Guid vehicleId, CancellationToken ct)
    {
        var canWrite = await authorization.AuthorizeAsync(User, FleetPermissions.OperationsWrite);
        var roster = await service.GetRosterAsync(vehicleId, canWrite.Succeeded, ct);
        return roster is null ? NotFound() : roster;
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult> Assign(Guid vehicleId, AssignVehicleCrewRequest request, CancellationToken ct) =>
        HandleResponse(await service.AssignAsync(vehicleId, request, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost("{assignmentId:guid}/duty")]
    public async Task<IActionResult> RecordDuty(Guid vehicleId, Guid assignmentId, RecordCrewDutyRequest request, CancellationToken ct) =>
        HandleResponse(await service.RecordDutyAsync(vehicleId, assignmentId, request, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpDelete("duty/{dutyId:guid}")]
    public async Task<IActionResult> RemoveDuty(Guid vehicleId, Guid dutyId, CancellationToken ct) =>
        HandleResponse(await service.RemoveDutyAsync(vehicleId, dutyId, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{assignmentId:guid}/release")]
    public async Task<IActionResult> Release(Guid vehicleId, Guid assignmentId, ReleaseVehicleCrewRequest request, CancellationToken ct) =>
        HandleResponse(await service.ReleaseAsync(vehicleId, assignmentId, request, Actor, ct));
}
