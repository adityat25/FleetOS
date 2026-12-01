using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Repositories;

public interface IVehicleBreakdownRepository : IRepository<VehicleBreakdown>
{
    Task<PagedResult<VehicleBreakdownDto>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken);

    Task<VehicleBreakdownDetailDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<VehicleBreakdown?> GetWithVehicleAsync(Guid id, CancellationToken cancellationToken);
}
