using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class TripRepository(FleetDbContext context)
    : EfRepository<Trip>(context), ITripRepository
{
    private IQueryable<Trip> WithCustomerAndAssignment => Entities
        .Include(x => x.Customer)
        .Include(x => x.Driver)
        .Include(x => x.Truck);

    public Task<PagedResult<Trip>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        WithCustomerAndAssignment
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToPageAsync(request, cancellationToken);

    public Task<Trip?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        WithCustomerAndAssignment
            .Include(x => x.Route)
            .Include(x => x.FuelEntries)
            .Include(x => x.TripExpenses)
            .Include(x => x.StatusHistories)
            .Include(x => x.Invoice)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<List<Trip>> ListWithBreakdownsByDriverAsync(Guid driverId) =>
        Entities
            .Include(x => x.TruckBreakdowns)
            .Where(x => x.DriverId == driverId)
            .ToListAsync();

    public Task<List<Trip>> ListCompletedForTruckMonthAsync(Guid truckId, int year, int month) =>
        Entities
            .Where(x =>
                x.TruckId == truckId &&
                x.TripStatus == TripStatusEnum.Completed &&
                x.ActualStartDate.HasValue &&
                x.ActualStartDate.Value.Year == year &&
                x.ActualStartDate.Value.Month == month)
            .ToListAsync();
}
