using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class PaymentRepository(FleetDbContext context)
    : EfRepository<Payment>(context), IPaymentRepository
{
    private IQueryable<Payment> WithDetails => Entities.AsNoTracking()
        .Include(x => x.Customer)
        .Include(x => x.Allocations);

    public Task<Payment?> GetWithAllocationsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Allocations)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<PagedResult<Payment>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        WithDetails
            .OrderByDescending(x => x.PaymentDate)
            .ThenBy(x => x.Id)
            .ToPageAsync(request, cancellationToken);

    public Task<Payment?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}
