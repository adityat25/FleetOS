using AutoMapper;
using AutoMapper.QueryableExtensions;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class TruckBreakdownRepository(FleetDbContext context, IMapper mapper)
    : EfRepository<TruckBreakdown>(context), ITruckBreakdownRepository
{
    public async Task<PagedResult<TruckBreakdownDto>> GetPageAsync(
        PagedRequest request,
        CancellationToken cancellationToken)
    {
        var query = Entities
            .AsNoTracking()
            .Where(x => !x.IsDeleted);
        var totalRecords = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(x => x.Truck)
            .Include(x => x.Trip)
            .OrderByDescending(x => x.BreakdownDate)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<TruckBreakdownDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<TruckBreakdownDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }

    public Task<TruckBreakdownDetailDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .AsNoTracking()
            .Include(x => x.Truck)
            .Include(x => x.Trip)
            .ProjectTo<TruckBreakdownDetailDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<TruckBreakdown?> GetWithTruckAsync(Guid id, CancellationToken cancellationToken) =>
        Entities
            .Include(x => x.Truck)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
}
