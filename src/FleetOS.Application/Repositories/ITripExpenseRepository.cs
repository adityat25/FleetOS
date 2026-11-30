using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Trips;

namespace FleetOS.Application.Repositories;

public interface ITripExpenseRepository : IRepository<TripExpense>
{
    Task<TripExpense> GetRequiredWithTripAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<TripExpense>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<List<TripExpense>> ListByTripAsync(Guid tripId, CancellationToken cancellationToken);

    Task<TripExpense?> GetWithTripAsync(Guid id, CancellationToken cancellationToken);
}
