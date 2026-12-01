using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Repositories;

public interface IVehicleRepository : IRepository<Vehicle>
{
    Task<PagedResult<Vehicle>> GetPageAsync(VehicleQuery request, bool legacy, CancellationToken cancellationToken);
    Task<List<Vehicle>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    Task<bool> HasOpenTripAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> HasDuplicateIdentifiersAsync(VehicleDetails details, Guid? currentId, CancellationToken cancellationToken);
    Task<List<Vehicle>> ListWithExpensesAsync();
    Task<List<Vehicle>> ListWithMaintenanceHistoryAsync();
}
