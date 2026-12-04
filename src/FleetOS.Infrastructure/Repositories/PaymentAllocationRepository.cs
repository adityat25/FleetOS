using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class PaymentAllocationRepository(FleetDbContext context)
    : EfRepository<PaymentAllocation>(context), IPaymentAllocationRepository
{
    public Task<PagedResult<PaymentAllocation>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Payment)
            .Include(x => x.Invoice)
            .OrderByDescending(x => x.CreatedAt)
            .ToPageAsync(request, cancellationToken);

    public Task<PaymentAllocation?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Payment)
            .Include(x => x.Invoice)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<PaymentAllocation?> GetWithInvoiceAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Payment)
            .Include(x => x.Invoice)
            .ThenInclude(x => x.PaymentAllocations)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
