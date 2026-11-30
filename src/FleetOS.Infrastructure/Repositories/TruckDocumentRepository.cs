using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class TruckDocumentRepository(FleetDbContext context)
    : EfRepository<TruckDocument>(context), ITruckDocumentRepository
{
    public Task<PagedResult<TruckDocument>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Truck)
            .AsNoTracking()
            .OrderBy(x => x.ExpiryDate)
            .ToPageAsync(request, cancellationToken);

    public Task<TruckDocument?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Truck)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
