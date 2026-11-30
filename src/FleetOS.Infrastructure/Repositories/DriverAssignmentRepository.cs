using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class DriverAssignmentRepository(FleetDbContext context)
    : EfRepository<DriverAssignment>(context), IDriverAssignmentRepository
{
    public Task<PagedResult<DriverAssignment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Driver)
            .Include(x => x.Truck)
            .OrderByDescending(x => x.AssignedDate)
            .ToPageAsync(request, cancellationToken);

    public Task<DriverAssignment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Driver)
            .Include(x => x.Truck)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
