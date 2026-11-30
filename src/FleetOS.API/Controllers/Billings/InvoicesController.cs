using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billing.Invoices.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Billings;

[Authorize(Policy = FleetPermissions.Billing)]
public sealed class InvoicesController
    : BaseController
{
    private readonly IInvoiceService
        _invoiceService;

    public InvoicesController(
        IInvoiceService invoiceService)
    {
        _invoiceService =
            invoiceService;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll(
            [FromQuery]
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _invoiceService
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
            await _invoiceService
                .GetByIdAsync(
                    id,
                    cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateInvoiceRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _invoiceService
                .CreateAsync(
                    request,
                    cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateInvoiceRequest request,
            CancellationToken cancellationToken)
    {
        return HandleResponse(
            await _invoiceService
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
            await _invoiceService
                .DeleteAsync(
                    id,
                    cancellationToken));
    }
}