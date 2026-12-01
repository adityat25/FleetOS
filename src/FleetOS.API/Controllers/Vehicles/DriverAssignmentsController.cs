using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Infrastructure.Services.Drivers;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;

[Authorize(Policy = FleetPermissions.OperationsRead)]
public class DriverAssignmentsController : BaseController
{
    private readonly IDriverAssignmentService
        _driverAssignmentService;

    public DriverAssignmentsController(
        IDriverAssignmentService driverAssignmentService)
    {
        _driverAssignmentService =
            driverAssignmentService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _driverAssignmentService.GetAllAsync(
                request,
                cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var response =
            await _driverAssignmentService
                .GetByIdAsync(
                    id,
                    cancellationToken);

        return HandleResponse(response);
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateDriverAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var response =
            await _driverAssignmentService
                .CreateAsync(
                    request,
                    cancellationToken);

        if (!response.Success)
        {
            return HandleResponse(response);
        }

        return CreatedAtAction(
            nameof(GetById),
            new
            {
                id = response.Data
            },
            response);
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateDriverAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var response =
            await _driverAssignmentService
                .UpdateAsync(
                    id,
                    request,
                    cancellationToken);

        return HandleResponse(response);
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var response =
            await _driverAssignmentService
                .DeleteAsync(
                    id,
                    cancellationToken);

        return HandleResponse(response);
    }
}