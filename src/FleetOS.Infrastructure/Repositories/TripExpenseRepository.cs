using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class TripExpenseRepository(FleetDbContext context)
    : EfRepository<TripExpense>(context), ITripExpenseRepository
{
    private IQueryable<TripExpense> WithTrip => Entities.Include(x => x.Trip);

    public Task<TripExpense> GetRequiredWithTripAsync(Guid id, CancellationToken cancellationToken) =>
        WithTrip.FirstAsync(x => x.Id == id, cancellationToken);

    public Task<PagedResult<TripExpense>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        WithTrip
            .AsNoTracking()
            .OrderByDescending(x => x.ExpenseDate)
            .ToPageAsync(request, cancellationToken);

    public Task<List<TripExpense>> ListByTripAsync(Guid tripId, CancellationToken cancellationToken) =>
        WithTrip
            .AsNoTracking()
            .Where(x => x.TripId == tripId)
            .OrderByDescending(x => x.ExpenseDate)
            .ToListAsync(cancellationToken);

    public Task<TripExpense?> GetWithTripAsync(Guid id, CancellationToken cancellationToken) =>
        WithTrip.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
