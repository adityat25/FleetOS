using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class VehicleRepository : EfRepository<Vehicle>, IVehicleRepository
{
    private readonly FleetDbContext _context;

    public VehicleRepository(FleetDbContext context) : base(context) => _context = context;

    public Task<PagedResult<Vehicle>> GetPageAsync(VehicleQuery request, bool legacy, CancellationToken cancellationToken)
    {
        var query = Entities.AsNoTracking();
        if (legacy)
            query = query.Where(vehicle => vehicle.VehicleType == VehicleTypeEnum.Truck ||
                vehicle.VehicleType == VehicleTypeEnum.Trailer || vehicle.VehicleType == VehicleTypeEnum.Container);
        if (request.VehicleType is { } type)
            query = query.Where(vehicle => vehicle.VehicleType == type);
        if (request.Towable is { } towable)
            query = query.Where(vehicle => (vehicle.VehicleType == VehicleTypeEnum.Trailer ||
                vehicle.VehicleType == VehicleTypeEnum.Container) == towable);
        if (request.Available is { } available)
            query = query.Where(vehicle => (vehicle.VehicleStatus == VehicleStatusEnum.Available) == available);
        if (request.UsesFuel is { } usesFuel)
            query = query.Where(vehicle => (vehicle.VehicleType != VehicleTypeEnum.Trailer &&
                vehicle.VehicleType != VehicleTypeEnum.Container && (vehicle.FuelType == FuelTypeEnum.Diesel ||
                    vehicle.FuelType == FuelTypeEnum.Petrol || vehicle.FuelType == FuelTypeEnum.CNG || vehicle.FuelType == FuelTypeEnum.LNG)) == usesFuel);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(vehicle => vehicle.VehicleNumber.Contains(search) ||
                (vehicle.RegistrationNumber != null && vehicle.RegistrationNumber.Contains(search)) ||
                vehicle.Manufacturer.Contains(search) || vehicle.Model.Contains(search));
        }

        return query.OrderBy(vehicle => vehicle.VehicleNumber).ToPageAsync(request, cancellationToken);
    }

    public Task<List<Vehicle>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        Entities.Where(vehicle => ids.Contains(vehicle.Id)).OrderBy(vehicle => vehicle.Id).ToListAsync(cancellationToken);

    public Task<bool> HasOpenTripAsync(Guid id, CancellationToken cancellationToken) =>
        _context.Trips.AnyAsync(trip => (trip.TripStatus == TripStatusEnum.Planned || trip.TripStatus == TripStatusEnum.InTransit) &&
            (trip.VehicleId == id || trip.VehicleAttachments.Any(attachment => attachment.VehicleId == id)), cancellationToken);

    public Task<bool> HasDuplicateIdentifiersAsync(VehicleDetails details, Guid? currentId, CancellationToken cancellationToken) =>
        Entities.IgnoreQueryFilters().AnyAsync(vehicle => vehicle.Id != currentId &&
            (vehicle.VehicleNumber == details.VehicleNumber ||
                (details.RegistrationNumber != null && vehicle.RegistrationNumber == details.RegistrationNumber) ||
                (details.ChassisNumber != null && vehicle.ChassisNumber == details.ChassisNumber) ||
                (details.EngineNumber != null && vehicle.EngineNumber == details.EngineNumber)), cancellationToken);

    public Task<List<Vehicle>> ListWithExpensesAsync() =>
        Entities
            .Include(x => x.FuelEntries)
            .Include(x => x.ServiceHistories)
            .Include(x => x.VehicleLoans)
                .ThenInclude(x => x.EMIInstallments)
            .ToListAsync();

    public Task<List<Vehicle>> ListWithMaintenanceHistoryAsync() =>
        Entities
            .Include(x => x.OdometerHistories)
            .Include(x => x.ServiceHistories)
                .ThenInclude(x => x.VehicleOdometerHistory)
            .Include(x => x.VehicleBreakdowns)
            .ToListAsync();
}
