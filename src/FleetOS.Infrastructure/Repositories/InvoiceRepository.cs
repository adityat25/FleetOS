using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class InvoiceRepository(FleetDbContext context)
    : EfRepository<Invoice>(context), IInvoiceRepository
{
    private IQueryable<Invoice> WithDetails => Entities.AsNoTracking()
        .Include(x => x.Customer)
        .Include(x => x.Trip)
        .Include(x => x.PaymentAllocations);

    public Task<PagedResult<Invoice>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        WithDetails
            .OrderByDescending(x => x.InvoiceDate)
            .ThenBy(x => x.Id)
            .ToPageAsync(request, cancellationToken);

    public Task<Invoice?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails.Include(x => x.PaymentAllocations).ThenInclude(x => x.Payment)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Invoice?> GetWithAllocationsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.PaymentAllocations)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
