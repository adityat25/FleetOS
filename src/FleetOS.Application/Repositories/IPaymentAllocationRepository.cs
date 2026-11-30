using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Application.Repositories;

public interface IPaymentAllocationRepository : IRepository<PaymentAllocation>
{
    Task<PagedResult<PaymentAllocation>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken);

    Task<PaymentAllocation?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<PaymentAllocation?> GetWithInvoiceAsync(Guid id, CancellationToken cancellationToken);
}
