using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trips;

[Authorize(Policy = FleetPermissions.Billing)]
public sealed class TripExpensesController
    : BaseController
{
    private readonly
        ITripExpenseService
            _service;

    public TripExpensesController(
        ITripExpenseService service)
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

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateTripExpenseRequest request,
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
            UpdateTripExpenseRequest request,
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