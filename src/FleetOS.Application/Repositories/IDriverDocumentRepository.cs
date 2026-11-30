using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Drivers;

namespace FleetOS.Application.Repositories;

public interface IDriverDocumentRepository : IRepository<DriverDocument>
{
    Task<PagedResult<DriverDocument>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<DriverDocument?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
