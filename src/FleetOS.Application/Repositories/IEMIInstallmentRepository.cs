using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Repositories;

public interface IEMIInstallmentRepository : IRepository<EMIInstallment>
{
    Task<PagedResult<EMIInstallment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<EMIInstallment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
