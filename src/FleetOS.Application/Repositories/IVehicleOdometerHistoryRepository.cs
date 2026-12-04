using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.VehicleOdometers.DTOs;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Repositories;

public interface IVehicleOdometerHistoryRepository : IRepository<VehicleOdometerHistory>
{
    Task<VehicleOdometerHistory?> GetLatestForVehicleAsync(Guid vehicleId, CancellationToken cancellationToken);

    Task<PagedResult<VehicleOdometerHistory>> GetPageAsync(
        VehicleOdometerQuery request,
        CancellationToken cancellationToken);

    Task<VehicleOdometerHistory?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<VehicleOdometerHistory?> GetLatestOtherReadingAsync(
        Guid vehicleId,
        Guid excludedId,
        CancellationToken cancellationToken);
}
