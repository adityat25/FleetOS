using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Billings.Interfaces;

public interface IInvoiceAdjustmentService
{
    Task<Result<Guid>> RequestAsync(InvoiceAdjustmentInput input, string actor, CancellationToken ct);
    Task<Result> ReviewAsync(Guid id, ReviewInvoiceAdjustment input, string actor, CancellationToken ct);
    Task<Result> PostAsync(Guid id, PostInvoiceAdjustment input, string actor, CancellationToken ct);
    Task<PagedResult<InvoiceAdjustmentDto>> ListAsync(InvoiceAdjustmentQuery query, CancellationToken ct);
    Task<TripBillingReconciliation?> ReconcileAsync(Guid tripId, CancellationToken ct);
    Task<List<Guid>> ResolveTripAsync(string reference, CancellationToken ct);
}
