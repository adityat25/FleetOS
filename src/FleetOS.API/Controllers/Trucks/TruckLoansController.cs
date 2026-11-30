using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Trucks;


[Authorize(Policy = FleetPermissions.Billing)]
public class TruckLoansController
: BaseController
{
    private readonly
        ITruckLoanService
        _truckLoanService;

    public TruckLoansController(
        ITruckLoanService truckLoanService)
    {
        _truckLoanService =
            truckLoanService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
        PagedRequest request,
            CancellationToken ct)
    {
        return HandleResponse(
            await _truckLoanService
                .GetAllAsync(
                    request,
                    ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult>
        GetById(
            Guid id,
            CancellationToken ct)
    {
        return HandleResponse(
            await _truckLoanService
                .GetByIdAsync(
                    id,
                    ct));
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateTruckLoanRequest request,
            CancellationToken ct)
    {
        var response =
            await _truckLoanService
                .CreateAsync(
                    request,
                    ct);

        if (!response.Success)
            return HandleResponse(
                response);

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
            UpdateTruckLoanRequest request,
            CancellationToken ct)
    {
        return HandleResponse(
            await _truckLoanService
                .UpdateAsync(
                    id,
                    request,
                    ct));
    }

    [HttpPost("{id:guid}/change-status")]
    public async Task<IActionResult>
        ChangeStatus(
            Guid id,
            ChangeTruckLoanStatusRequest request,
            CancellationToken ct)
    {
        return HandleResponse(
            await _truckLoanService
                .ChangeStatusAsync(
                    id,
                    request,
                    ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult>
        Delete(
            Guid id,
            CancellationToken ct)
    {
        return HandleResponse(
            await _truckLoanService
                .DeleteAsync(
                    id,
                    ct));
    }
}
