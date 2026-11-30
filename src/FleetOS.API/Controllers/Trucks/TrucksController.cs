using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trucks;

[Authorize(Policy = FleetPermissions.OperationsRead)]
public class TrucksController : BaseController
{
    private readonly ITruckService _truckService;

    public TrucksController(
        ITruckService truckService)
    {
        _truckService = truckService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
    [FromQuery] PagedRequest request,
    CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _truckService.GetAllAsync(
                request,
                cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _truckService.GetByIdAsync(
                id,
                cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateTruckRequest dto,
        CancellationToken cancellationToken)
    {
        var result =
            await _truckService.CreateAsync(
                dto,
                cancellationToken);

        if (!result.Success)
            return HandleResponse(result);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Data },
            result);
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateTruckRequest dto,
        CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _truckService.UpdateAsync(
                id,
                dto,
                cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _truckService.DeleteAsync(
                id,
                cancellationToken));
    }
}