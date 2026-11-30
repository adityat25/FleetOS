using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class TruckOdometerHistoryRepository(FleetDbContext context)
    : EfRepository<TruckOdometerHistory>(context), ITruckOdometerHistoryRepository
{
    public Task<TruckOdometerHistory?> GetLatestForTruckAsync(Guid truckId, CancellationToken cancellationToken) =>
        Entities
            .Where(x => x.TruckId == truckId)
            .OrderByDescending(x => x.ReadingDate)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PagedResult<TruckOdometerHistory>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Truck)
            .OrderByDescending(x => x.ReadingDate)
            .ToPageAsync(request, cancellationToken);

    public Task<TruckOdometerHistory?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Truck)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<TruckOdometerHistory?> GetLatestOtherReadingAsync(
        Guid truckId,
        Guid excludedId,
        CancellationToken cancellationToken) =>
        Entities
            .Where(x => x.TruckId == truckId && x.Id != excludedId)
            .OrderByDescending(x => x.ReadingDate)
            .FirstOrDefaultAsync(cancellationToken);
}
