using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Shared.DTOs;
using FleetOS.Application.Features.Shared.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Shared;

public class RoutesController
    : BaseController
{
    private readonly IRouteService
        _routeService;

    public RoutesController(
        IRouteService routeService)
    {
        _routeService =
            routeService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
    {
        var response =
            await _routeService
                .GetAllAsync(
                    request,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var response =
            await _routeService
                .GetByIdAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateRouteRequest request,
        CancellationToken cancellationToken)
    {
        var response =
            await _routeService
                .CreateAsync(
                    request,
                    cancellationToken);

        if (!response.Success)
        {
            return HandleResponse(
                response);
        }

        return CreatedAtAction(
            nameof(GetById),
            new
            {
                id = response.Data
            },
            response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateRouteRequest request,
        CancellationToken cancellationToken)
    {
        var response =
            await _routeService
                .UpdateAsync(
                    id,
                    request,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var response =
            await _routeService
                .DeleteAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }
}