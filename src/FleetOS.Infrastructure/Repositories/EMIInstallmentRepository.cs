using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class EMIInstallmentRepository(FleetDbContext context)
    : EfRepository<EMIInstallment>(context), IEMIInstallmentRepository
{
    public Task<PagedResult<EMIInstallment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.TruckLoan)
            .AsNoTracking()
            .OrderBy(x => x.DueDate)
            .ToPageAsync(request, cancellationToken);

    public Task<EMIInstallment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.TruckLoan)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
