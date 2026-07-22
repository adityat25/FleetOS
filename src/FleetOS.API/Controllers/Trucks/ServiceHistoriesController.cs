using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trucks;

public class ServiceHistoriesController
    : BaseController
{
    private readonly
        IServiceHistoryService
        _serviceHistoryService;

    public ServiceHistoriesController(
        IServiceHistoryService
            serviceHistoryService)
    {
        _serviceHistoryService =
            serviceHistoryService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _serviceHistoryService
                .GetAllAsync(
                    request,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult>
        GetById(
            Guid id,
            CancellationToken cancellationToken)
    {
        var response =
            await _serviceHistoryService
                .GetByIdAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateServiceHistoryRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _serviceHistoryService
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
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateServiceHistoryRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _serviceHistoryService
                .UpdateAsync(
                    id,
                    request,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult>
        Delete(
            Guid id,
            CancellationToken cancellationToken)
    {
        var response =
            await _serviceHistoryService
                .DeleteAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }
}