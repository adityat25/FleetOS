using AutoMapper;
using AutoMapper.QueryableExtensions;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class VehicleBreakdownRepository(FleetDbContext context, IMapper mapper)
    : EfRepository<VehicleBreakdown>(context), IVehicleBreakdownRepository
{
    public async Task<PagedResult<VehicleBreakdownDto>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken)
    {
        var query = Entities
            .AsNoTracking()
            .Where(x => !x.IsDeleted);
        var totalRecords = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(x => x.Vehicle)
            .Include(x => x.Trip)
            .OrderByDescending(x => x.BreakdownDate)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<VehicleBreakdownDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<VehicleBreakdownDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }

    public Task<VehicleBreakdownDetailDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Vehicle)
            .Include(x => x.Trip)
            .ProjectTo<VehicleBreakdownDetailDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<VehicleBreakdown?> GetWithVehicleAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Vehicle)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
}
