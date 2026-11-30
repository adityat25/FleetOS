using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Application.Repositories;

public interface IInvoiceRepository : IRepository<Invoice>
{
    Task<PagedResult<Invoice>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<Invoice?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<Invoice?> GetWithAllocationsAsync(Guid id, CancellationToken cancellationToken);
}
