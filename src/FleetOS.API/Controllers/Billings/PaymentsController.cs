using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Billings;

[Authorize(Policy = FleetPermissions.Billing)]
public sealed class PaymentsController
    : BaseController
{
    private readonly IPaymentService
        _paymentService;

    public PaymentsController(
        IPaymentService paymentService)
    {
        _paymentService =
            paymentService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _paymentService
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
            await _paymentService
                .GetByIdAsync(
                    id,
                    cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreatePaymentRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _paymentService
                .CreateAsync(
                    request,
                    cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdatePaymentRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _paymentService
                .UpdateAsync(
                    id,
                    request,
                    cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult>
        Delete(
            Guid id,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _paymentService
                .DeleteAsync(
                    id,
                    cancellationToken));
    }
}