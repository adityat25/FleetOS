using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Application.Repositories;

public interface ITruckOdometerHistoryRepository : IRepository<TruckOdometerHistory>
{
    Task<TruckOdometerHistory?> GetLatestForTruckAsync(Guid truckId, CancellationToken cancellationToken);

    Task<PagedResult<TruckOdometerHistory>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken);

    Task<TruckOdometerHistory?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<TruckOdometerHistory?> GetLatestOtherReadingAsync(
        Guid truckId,
        Guid excludedId,
        CancellationToken cancellationToken);
}
