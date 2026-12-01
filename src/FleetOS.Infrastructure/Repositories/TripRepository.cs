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
        .Include(x => x.Vehicle);

    public Task<PagedResult<Trip>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        WithCustomerAndAssignment
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToPageAsync(request, cancellationToken);

    public Task<Trip?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        WithCustomerAndAssignment
            .AsSplitQuery()
            .Include(x => x.VehicleAttachments)
            .Include(x => x.Route)
            .Include(x => x.FuelEntries)
            .Include(x => x.TripExpenses)
            .Include(x => x.StatusHistories)
            .Include(x => x.Invoice)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Trip?> GetWithAttachmentsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities.Include(trip => trip.VehicleAttachments).FirstOrDefaultAsync(trip => trip.Id == id, cancellationToken);

    public Task<List<Trip>> ListWithBreakdownsByDriverAsync(Guid driverId) =>
        Entities
            .Include(x => x.VehicleBreakdowns)
            .Where(x => x.DriverId == driverId)
            .ToListAsync();

    public Task<List<Trip>> ListCompletedForVehicleMonthAsync(Guid vehicleId, int year, int month) =>
        Entities
            .Where(x =>
                x.VehicleId == vehicleId &&
                x.TripStatus == TripStatusEnum.Completed &&
                x.ActualStartDate.HasValue &&
                x.ActualStartDate.Value.Year == year &&
                x.ActualStartDate.Value.Month == month)
            .ToListAsync();
}
