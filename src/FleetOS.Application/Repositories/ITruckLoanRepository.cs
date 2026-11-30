using FleetOS.Application.Common.Pagination;

namespace FleetOS.Application.Repositories;

public interface ITruckLoanRepository : IRepository<TruckLoan>
{
    Task<PagedResult<TruckLoan>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<TruckLoan?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
}
