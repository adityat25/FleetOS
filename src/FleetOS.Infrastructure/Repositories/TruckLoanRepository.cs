using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class TruckLoanRepository(FleetDbContext context)
    : EfRepository<TruckLoan>(context), ITruckLoanRepository
{
    public Task<PagedResult<TruckLoan>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Truck)
            .AsNoTracking()
            .OrderByDescending(x => x.LoanStartDate)
            .ToPageAsync(request, cancellationToken);

    public Task<TruckLoan?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Truck)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
