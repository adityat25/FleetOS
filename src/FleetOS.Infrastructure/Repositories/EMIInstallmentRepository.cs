using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class EMIInstallmentRepository(FleetDbContext context)
    : EfRepository<EMIInstallment>(context), IEMIInstallmentRepository
{
    public Task<PagedResult<EMIInstallment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.VehicleLoan)
            .AsNoTracking()
            .OrderBy(x => x.DueDate)
            .ToPageAsync(request, cancellationToken);

    public Task<EMIInstallment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.VehicleLoan)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
