using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class DriverDocumentRepository(FleetDbContext context)
    : EfRepository<DriverDocument>(context), IDriverDocumentRepository
{
    public Task<PagedResult<DriverDocument>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Driver)
            .AsNoTracking()
            .OrderBy(x => x.ExpiryDate)
            .ToPageAsync(request, cancellationToken);

    public Task<DriverDocument?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Driver)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
