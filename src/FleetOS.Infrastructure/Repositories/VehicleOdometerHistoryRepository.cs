using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.VehicleOdometers.DTOs;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class VehicleOdometerHistoryRepository(FleetDbContext context)
    : EfRepository<VehicleOdometerHistory>(context), IVehicleOdometerHistoryRepository
{
    public Task<VehicleOdometerHistory?> GetLatestForVehicleAsync(Guid vehicleId, CancellationToken cancellationToken) =>
        Entities
            .Where(x => x.VehicleId == vehicleId)
            .OrderByDescending(x => x.ReadingDate)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PagedResult<VehicleOdometerHistory>> GetPageAsync(
        VehicleOdometerQuery request,
        CancellationToken cancellationToken)
    {
        var query = Entities.AsNoTracking();
        if (request.VehicleId is { } vehicleId)
            query = query.Where(x => x.VehicleId == vehicleId);

        return query
            .Include(x => x.Vehicle)
            .OrderByDescending(x => x.ReadingDate)
            .ThenBy(x => x.Id)
            .ToPageAsync(request, cancellationToken);
    }

    public Task<VehicleOdometerHistory?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Vehicle)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<VehicleOdometerHistory?> GetLatestOtherReadingAsync(
        Guid vehicleId,
        Guid excludedId,
        CancellationToken cancellationToken) =>
        Entities
            .Where(x => x.VehicleId == vehicleId && x.Id != excludedId)
            .OrderByDescending(x => x.ReadingDate)
            .FirstOrDefaultAsync(cancellationToken);
}
