using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trucks;

public class TruckDocumentsController
    : BaseController
{
    private readonly
        ITruckDocumentService
        _truckDocumentService;

    public TruckDocumentsController(
        ITruckDocumentService
            truckDocumentService)
    {
        _truckDocumentService =
            truckDocumentService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _truckDocumentService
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
            await _truckDocumentService
                .GetByIdAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateTruckDocumentRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _truckDocumentService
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
            UpdateTruckDocumentRequest request,
            CancellationToken cancellationToken)
    {
        var response =
            await _truckDocumentService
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
            await _truckDocumentService
                .DeleteAsync(
                    id,
                    cancellationToken);

        return HandleResponse(
            response);
    }
}