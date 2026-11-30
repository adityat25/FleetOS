using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trips;

[Authorize(Policy = FleetPermissions.OperationsRead)]
public sealed class FuelEntriesController
    : BaseController
{
    private readonly IFuelEntryService
        _service;

    public FuelEntriesController(
        IFuelEntryService service)
    {
        _service = service;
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

    [HttpGet("trip/{tripId:guid}")]
    public async Task<IActionResult>
        GetByTripId(
            Guid tripId,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _service
                .GetByTripIdAsync(
                    tripId,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateFuelEntryRequest request,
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
            UpdateFuelEntryRequest request,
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