using FleetOS.Application.Common.Pagination;

namespace FleetOS.Application.Repositories;

public interface IVehicleLoanRepository : IRepository<VehicleLoan>
{
    Task<PagedResult<VehicleLoan>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<VehicleLoan?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
