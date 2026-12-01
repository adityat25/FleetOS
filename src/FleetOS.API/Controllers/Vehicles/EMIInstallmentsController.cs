using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles
{
    [Authorize(Policy = FleetPermissions.Billing)]
    public class EMIInstallmentsController
    : BaseController
    {
        private readonly
            IEMIInstallmentService
            _emiService;

        public EMIInstallmentsController(
            IEMIInstallmentService emiService)
        {
            _emiService = emiService;
        }

        [HttpGet]
        public async Task<IActionResult>
            GetAll(
                [FromQuery]
            PagedRequest request,
                CancellationToken ct)
        {
            return HandleResponse(
                await _emiService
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
                await _emiService
                    .GetByIdAsync(
                        id,
                        ct));
        }

        [HttpPost]
        public async Task<IActionResult>
            Create(
                CreateEMIInstallmentRequest request,
                CancellationToken ct)
        {
            var response =
                await _emiService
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

        [HttpPost("{id:guid}/mark-paid")]
        public async Task<IActionResult>
            MarkAsPaid(
                Guid id,
                UpdateEMIInstallmentRequest request,
                CancellationToken ct)
        {
            return HandleResponse(
                await _emiService
                    .MarkAsPaidAsync(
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
                await _emiService
                    .DeleteAsync(
                        id,
                        ct));
        }
    }
}
