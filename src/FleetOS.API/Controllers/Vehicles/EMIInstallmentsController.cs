using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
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

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, UpdateScheduleRequest request,
            [FromServices] FleetDbContext db, CancellationToken ct)
        {
            if (request.EMIAmount is null or < 0.01m)
                return BadRequest(new { message = "Enter a scheduled amount of at least 0.01." });

            var updatedAt = DateTime.UtcNow;
            var updatedBy = User.Identity?.Name ?? "System";
            var rows = await db.EMIs.Where(row => row.Id == id &&
                (row.Status == EMIStatusEnum.Pending || row.Status == EMIStatusEnum.Overdue))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.DueDate, request.DueDate!.Value)
                    .SetProperty(row => row.EMIAmount, request.EMIAmount!.Value)
                    .SetProperty(row => row.UpdatedAt, updatedAt)
                    .SetProperty(row => row.UpdatedBy, updatedBy), ct);

            if (rows > 0)
                return NoContent();
            return await db.EMIs.AnyAsync(row => row.Id == id, ct)
                ? Conflict(new { message = "Installments with payments cannot be rescheduled." })
                : NotFound(new { message = "EMI installment not found." });
        }

        public sealed record UpdateScheduleRequest([Required] DateOnly? DueDate, [Required] decimal? EMIAmount);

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
