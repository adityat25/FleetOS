using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Repositories;

public interface IVehicleDocumentRepository : IRepository<VehicleDocument>
{
    Task<PagedResult<VehicleDocument>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<VehicleDocument?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
