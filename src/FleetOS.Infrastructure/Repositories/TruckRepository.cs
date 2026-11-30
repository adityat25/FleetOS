using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class TruckRepository(FleetDbContext context)
    : EfRepository<Truck>(context), ITruckRepository
{
    public Task<List<Truck>> ListWithExpensesAsync() =>
        Entities
            .Include(x => x.FuelEntries)
            .Include(x => x.ServiceHistories)
            .Include(x => x.TruckLoans)
                .ThenInclude(x => x.EMIInstallments)
            .ToListAsync();

    public Task<List<Truck>> ListWithMaintenanceHistoryAsync() =>
        Entities
            .Include(x => x.OdometerHistories)
            .Include(x => x.ServiceHistories)
                .ThenInclude(x => x.TruckOdometerHistory)
            .Include(x => x.TruckBreakdowns)
            .ToListAsync();
}
