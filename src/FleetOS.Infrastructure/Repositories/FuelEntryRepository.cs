using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class FuelEntryRepository(FleetDbContext context)
    : EfRepository<FuelEntry>(context), IFuelEntryRepository
{
    private IQueryable<FuelEntry> WithDetails => Entities
        .Include(x => x.Trip)
        .Include(x => x.Vehicle)
        .Include(x => x.Driver);

    public Task<FuelEntry> GetRequiredWithDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails.FirstAsync(x => x.Id == id, cancellationToken);

    public Task<PagedResult<FuelEntry>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        WithDetails
            .AsNoTracking()
            .OrderByDescending(x => x.FuelDate)
            .ToPageAsync(request, cancellationToken);

    public Task<FuelEntry?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<List<FuelEntry>> ListByTripAsync(Guid tripId, CancellationToken cancellationToken) =>
        WithDetails
            .AsNoTracking()
            .Where(x => x.TripId == tripId)
            .OrderByDescending(x => x.FuelDate)
            .ToListAsync(cancellationToken);
}
