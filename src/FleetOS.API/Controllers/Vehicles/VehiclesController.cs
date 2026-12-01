using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;

[Route("api/vehicles")]
[Authorize(Policy = FleetPermissions.OperationsRead)]
public sealed class VehiclesController(IVehicleService vehicles) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] VehicleQuery request, CancellationToken cancellationToken) =>
        HandleResponse(await vehicles.GetAllAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        HandleResponse(await vehicles.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    public async Task<IActionResult> Create(CreateVehicleRequest request, CancellationToken cancellationToken)
    {
        var result = await vehicles.CreateAsync(request, cancellationToken);
        return result.Success
            ? Created($"{Request.PathBase}{Request.Path}/{result.Data}", result)
            : HandleResponse(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    public async Task<IActionResult> Update(Guid id, UpdateVehicleRequest request, CancellationToken cancellationToken) =>
        HandleResponse(await vehicles.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        HandleResponse(await vehicles.DeleteAsync(id, cancellationToken));
}
