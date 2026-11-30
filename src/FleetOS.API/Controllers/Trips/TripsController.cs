using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trips;

[Authorize(Policy = FleetPermissions.OperationsRead)]
public sealed class TripsController
    : BaseController
{
    private readonly ITripService
        _tripService;

    public TripsController(
        ITripService tripService)
    {
        _tripService = tripService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _tripService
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
            await _tripService
                .GetByIdAsync(
                    id,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateTripRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _tripService
                .CreateAsync(
                    request,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateTripRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _tripService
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
            await _tripService
                .DeleteAsync(
                    id,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost("{id:guid}/start")]
    public async Task<IActionResult>
        StartTrip(
            Guid id,
            StartTripRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _tripService
                .StartTripAsync(
                    id,
                    request,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult>
        CompleteTrip(
            Guid id,
            CompleteTripRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _tripService
                .CompleteTripAsync(
                    id,
                    request,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost("{id:guid}/advance")]
    public async Task<IActionResult>
        AddAdvance(
            Guid id,
            AddAdvanceRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _tripService
                .AddAdvanceAsync(
                    id,
                    request,
                    cancellationToken));
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult>
        CancelTrip(
            Guid id,
            CancelTripRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _tripService
                .CancelTripAsync(
                    id,
                    request,
                    cancellationToken));
    }
}