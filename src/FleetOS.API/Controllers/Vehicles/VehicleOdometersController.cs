using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.VehicleOdometers.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;

[Route("api/vehicleodometers")]


[Route("api/truckodometers")]


[Authorize(Policy = FleetPermissions.OperationsRead)]
public sealed class
    VehicleOdometersController
    : BaseController
{
    private readonly
        IVehicleOdometerService
        _service;

    public VehicleOdometersController(
        IVehicleOdometerService service)
    {
        _service =
            service;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetAllAsync(
                    request,
                    cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult>
        GetById(
            Guid id,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetByIdAsync(
                    id,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateVehicleOdometerRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .CreateAsync(
                    request,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateVehicleOdometerRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .UpdateAsync(
                    id,
                    request,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult>
        Delete(
            Guid id,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .DeleteAsync(
                    id,
                    cancellationToken));
    }
}