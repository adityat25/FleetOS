using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.TruckOdometers.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trucks;

public sealed class
    TruckOdometersController
    : BaseController
{
    private readonly
        ITruckOdometerService
        _service;

    public TruckOdometersController(
        ITruckOdometerService service)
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

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateTruckOdometerRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .CreateAsync(
                    request,
                    cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateTruckOdometerRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .UpdateAsync(
                    id,
                    request,
                    cancellationToken));
    }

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