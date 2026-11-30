using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Trips;

namespace FleetOS.Application.Repositories;

public interface IFuelEntryRepository : IRepository<FuelEntry>
{
    Task<FuelEntry> GetRequiredWithDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<FuelEntry>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<FuelEntry?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<List<FuelEntry>> ListByTripAsync(Guid tripId, CancellationToken cancellationToken);
}
