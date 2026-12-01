using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class VehicleDocumentRepository(FleetDbContext context)
    : EfRepository<VehicleDocument>(context), IVehicleDocumentRepository
{
    public Task<PagedResult<VehicleDocument>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Vehicle)
            .AsNoTracking()
            .OrderBy(x => x.ExpiryDate)
            .ToPageAsync(request, cancellationToken);

    public Task<VehicleDocument?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Vehicle)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
