using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;

[Route("api/vehicle-maintenance")]
public sealed class VehicleMaintenanceController(IMaintenanceScheduleService service, IConfiguration settings) : BaseController
{
    private string Actor => User.Identity?.Name ?? "Staff";

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    [HttpGet("types")]
    public Task<List<VehicleTypeLookup>> Types([FromQuery] int? includeId, CancellationToken ct) =>
        service.GetTypesAsync(includeId, ct);

    [Authorize(Policy = FleetPermissions.Admin)]
    [HttpGet("templates")]
    public Task<List<MaintenanceTemplateDto>> Templates(CancellationToken ct) => service.GetTemplatesAsync(ct);

    [Authorize(Policy = FleetPermissions.Admin)]
    [HttpPost("templates")]
    public async Task<IActionResult> Create(MaintenanceTemplateInput input, CancellationToken ct) =>
        HandleResponse(await service.SaveDraftAsync(null, input, Actor, ct));

    [Authorize(Policy = FleetPermissions.Admin)]
    [HttpPut("templates/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, MaintenanceTemplateInput input, CancellationToken ct) =>
        HandleResponse(await service.SaveDraftAsync(id, input, Actor, ct));

    [Authorize(Policy = FleetPermissions.Admin)]
    [HttpPost("templates/{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, MaintenanceRevisionInput input, CancellationToken ct) =>
        HandleResponse(await service.ChangePublicationAsync(id, input.Revision, true, Actor, ct));

    [Authorize(Policy = FleetPermissions.Admin)]
    [HttpPost("templates/{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, MaintenanceRevisionInput input, CancellationToken ct) =>
        HandleResponse(await service.ChangePublicationAsync(id, input.Revision, false, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    [HttpGet("{id:guid}/configuration")]
    public async Task<ActionResult<MaintenanceConfigurationDto>> Configuration(Guid id, CancellationToken ct) =>
        await service.GetConfigurationAsync(id, ct) is { } value ? value : NotFound();

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{id:guid}/assignment")]
    public async Task<IActionResult> Assignment(Guid id, MaintenanceAssignmentInput input, CancellationToken ct) =>
        HandleResponse(await service.AssignAsync(id, input, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{id:guid}/overrides/{type:int}")]
    public async Task<IActionResult> Override(Guid id, ServiceTypeEnum type, MaintenanceOverrideUpdate input, CancellationToken ct) =>
        HandleResponse(await service.SetOverrideAsync(id, type, input, Actor, ct));

    [Authorize(Policy = FleetPermissions.MaintenancePredictions)]
    [HttpGet("overview")]
    public async Task<ActionResult<List<ServicePredictionDto>>> Overview(CancellationToken ct)
    {
        if (!settings.GetValue("Fleet:UseScheduledMaintenance", false))
            return NotFound();
        return await service.GetOverviewAsync(5, false, ct);
    }

    [Authorize(Policy = FleetPermissions.MaintenancePredictions)]
    [HttpGet("{id:guid}/status")]
    public async Task<ActionResult<VehicleMaintenanceStatusDto>> Status(Guid id, CancellationToken ct) =>
        await service.GetStatusAsync(id, ct) is { } value ? value : NotFound();

    [Authorize(Policy = FleetPermissions.MaintenancePredictions)]
    [HttpGet("lookup")]
    public async Task<ActionResult<VehicleMaintenanceStatusDto>> Lookup([FromQuery] string reference, CancellationToken ct)
    {
        var vehicles = await service.ResolveExactVehicleAsync(reference, ct);
        if (vehicles.Count > 1)
            return Conflict(Result.Failure("More than one vehicle matches that identifier."));
        return vehicles.Count == 1 && await service.GetStatusAsync(vehicles[0], ct) is { } value ? value : NotFound();
    }
}
