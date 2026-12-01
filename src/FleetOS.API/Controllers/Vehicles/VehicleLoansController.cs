using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;


[Route("api/vehicleloans")]



[Route("api/truckloans")]



[Authorize(Policy = FleetPermissions.Billing)]
public class VehicleLoansController
: BaseController
{
    private readonly
        IVehicleLoanService
        _vehicleLoanService;

    public VehicleLoansController(
        IVehicleLoanService vehicleLoanService)
    {
        _vehicleLoanService =
            vehicleLoanService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
        PagedRequest request,
            CancellationToken ct)
    {
        return HandleResponse(
            await _vehicleLoanService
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
            await _vehicleLoanService
                .GetByIdAsync(
                    id,
                    ct));
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateVehicleLoanRequest request,
            CancellationToken ct)
    {
        var response =
            await _vehicleLoanService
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
            UpdateVehicleLoanRequest request,
            CancellationToken ct)
    {
        return HandleResponse(
            await _vehicleLoanService
                .UpdateAsync(
                    id,
                    request,
                    ct));
    }

    [HttpPost("{id:guid}/change-status")]
    public async Task<IActionResult>
        ChangeStatus(
            Guid id,
            ChangeVehicleLoanStatusRequest request,
            CancellationToken ct)
    {
        return HandleResponse(
            await _vehicleLoanService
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
            await _vehicleLoanService
                .DeleteAsync(
                    id,
                    ct));
    }
}
