using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Application.Repositories;

public interface ITruckDocumentRepository : IRepository<TruckDocument>
{
    Task<PagedResult<TruckDocument>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<TruckDocument?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
