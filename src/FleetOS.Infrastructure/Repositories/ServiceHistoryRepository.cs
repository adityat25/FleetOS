using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class ServiceHistoryRepository(FleetDbContext context)
    : EfRepository<ServiceHistory>(context), IServiceHistoryRepository
{
    public Task<PagedResult<ServiceHistory>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Truck)
            .Include(x => x.TruckOdometerHistory)
            .AsNoTracking()
            .OrderByDescending(x => x.ServiceDate)
            .ToPageAsync(request, cancellationToken);

    public Task<ServiceHistory?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Truck)
            .Include(x => x.TruckOdometerHistory)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
