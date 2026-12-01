using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trucks;

[Authorize(Policy = FleetPermissions.OperationsRead)]
public sealed class TruckBreakdownsController(ITruckBreakdownService service) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PagedRequest request, CancellationToken cancellationToken) =>
        HandleResponse(await service.GetAllAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        HandleResponse(await service.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    public async Task<IActionResult> Create(CreateTruckBreakdownRequest request, CancellationToken cancellationToken) =>
        HandleResponse(await service.CreateAsync(request, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    public async Task<IActionResult> Update(Guid id, UpdateTruckBreakdownRequest request, CancellationToken cancellationToken) =>
        HandleResponse(await service.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        HandleResponse(await service.DeleteAsync(id, cancellationToken));
}
