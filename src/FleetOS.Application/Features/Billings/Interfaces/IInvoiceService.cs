using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billing.Invoices.DTOs;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Billings.Interfaces;

public interface IInvoiceService
{
    Task<Result> IssueAsync(Guid id, string actor, CancellationToken cancellationToken);
    Task<Result<Guid>>
        CreateAsync(
            CreateInvoiceRequest request,
            CancellationToken cancellationToken);

    Task<Result<PagedResult<InvoiceDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<InvoiceDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdateInvoiceRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}