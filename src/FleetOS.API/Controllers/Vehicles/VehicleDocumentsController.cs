using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;

[Route("api/vehicledocuments")]


[Route("api/truckdocuments")]


[Authorize(Policy = FleetPermissions.OperationsRead)]
public class VehicleDocumentsController
    : BaseController
{
    private readonly
        IVehicleDocumentService
        _vehicleDocumentService;

    public VehicleDocumentsController(
        IVehicleDocumentService
            vehicleDocumentService)
    {
        _vehicleDocumentService =
            vehicleDocumentService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _vehicleDocumentService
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
            await _vehicleDocumentService
                .GetByIdAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateVehicleDocumentRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _vehicleDocumentService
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

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateVehicleDocumentRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _vehicleDocumentService
                .UpdateAsync(
                    id,
                    request,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult>
        Delete(
            Guid id,
            CancellationToken cancellationToken)
    {
        var response =
            await _vehicleDocumentService
                .DeleteAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }
}