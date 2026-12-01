using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Repositories;

public interface IServiceHistoryRepository : IRepository<ServiceHistory>
{
    Task<PagedResult<ServiceHistory>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<ServiceHistory?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
