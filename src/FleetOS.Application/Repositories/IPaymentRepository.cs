using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Application.Repositories;

public interface IPaymentRepository : IRepository<Payment>
{
    Task<Payment?> GetWithAllocationsAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<Payment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<Payment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
