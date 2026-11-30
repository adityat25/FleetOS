using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class PaymentRepository(FleetDbContext context)
    : EfRepository<Payment>(context), IPaymentRepository
{
    public Task<Payment?> GetWithAllocationsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Allocations)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<PagedResult<Payment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Customer)
            .OrderByDescending(x => x.PaymentDate)
            .ToPageAsync(request, cancellationToken);

    public Task<Payment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Allocations)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
