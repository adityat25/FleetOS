using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Trips;

namespace FleetOS.Application.Repositories;

public interface ITripRepository : IRepository<Trip>
{
    Task<PagedResult<Trip>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<Trip?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<List<Trip>> ListWithBreakdownsByDriverAsync(Guid driverId);

    Task<List<Trip>> ListCompletedForTruckMonthAsync(Guid truckId, int year, int month);
}
