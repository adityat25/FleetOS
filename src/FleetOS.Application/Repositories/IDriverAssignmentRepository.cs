using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Repositories;

public interface IDriverAssignmentRepository : IRepository<DriverAssignment>
{
    Task<PagedResult<DriverAssignment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<DriverAssignment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
