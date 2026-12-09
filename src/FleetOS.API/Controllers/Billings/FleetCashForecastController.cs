using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Billings;

[Route("api/fleet-cash-forecast")]
[Authorize(Policy = FleetPermissions.Billing)]
public sealed class FleetCashForecastController(IFleetCashForecastService service) : BaseController
{
    [HttpGet("sources")]
    public Task<CashForecastInputs> Sources(CancellationToken ct) => service.SourcesAsync(ct);

    [HttpPost("preview")]
    public async Task<IActionResult> Preview(FleetCashForecastInput input, CancellationToken ct) =>
        HandleResponse(await service.CalculateAsync(input, false, User.Identity?.Name ?? "Staff", ct));

    [HttpGet("snapshots")]
    public Task<List<CashForecastSnapshotSummary>> Snapshots(CancellationToken ct) => service.ListSnapshotsAsync(ct);

    [HttpGet("snapshots/{id:guid}")]
    public async Task<ActionResult<FleetCashForecastDto>> Snapshot(Guid id, CancellationToken ct) =>
        await service.GetSnapshotAsync(id, ct) is { } snapshot ? snapshot : NotFound();

    [HttpPost("snapshots")]
    public async Task<IActionResult> Publish(FleetCashForecastInput input, CancellationToken ct) =>
        HandleResponse(await service.CalculateAsync(input, true, User.Identity?.Name ?? "Staff", ct));
}
