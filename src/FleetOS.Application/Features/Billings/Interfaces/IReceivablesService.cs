using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;

namespace FleetOS.Application.Features.Billings.Interfaces;

public interface IReceivablesService
{
    Task<ReceivablesTotals> SummaryAsync(CancellationToken ct);
    Task<PagedResult<ReceivableCustomer>> CustomersAsync(ReceivablesQuery query, CancellationToken ct);
    Task<PagedResult<ReceivableInvoice>> InvoicesAsync(Guid customerId, PagedRequest query, CancellationToken ct);
}
