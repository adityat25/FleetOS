using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class VehicleLoanRepository(FleetDbContext context)
    : EfRepository<VehicleLoan>(context), IVehicleLoanRepository
{
    public Task<PagedResult<VehicleLoan>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Vehicle)
            .AsNoTracking()
            .OrderByDescending(x => x.LoanStartDate)
            .ToPageAsync(request, cancellationToken);

    public Task<VehicleLoan?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Vehicle)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
