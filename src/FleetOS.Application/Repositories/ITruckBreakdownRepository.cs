using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Application.Repositories;

public interface ITruckBreakdownRepository : IRepository<TruckBreakdown>
{
    Task<PagedResult<TruckBreakdownDto>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken);

    Task<TruckBreakdownDetailDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<TruckBreakdown?> GetWithTruckAsync(Guid id, CancellationToken cancellationToken);
}
