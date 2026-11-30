using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Application.Repositories;

public interface ITruckRepository : IRepository<Truck>
{
    Task<List<Truck>> ListWithExpensesAsync();

    Task<List<Truck>> ListWithMaintenanceHistoryAsync();
}
