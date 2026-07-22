using AutoMapper;
using AutoMapper.QueryableExtensions;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using FleetOS.Domain.Factories.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trucks;

public sealed class TruckBreakdownService
    : ITruckBreakdownService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public TruckBreakdownService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateTruckBreakdownRequest request,
            CancellationToken cancellationToken)
    {
        var truck =
            await _context.Trucks
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == request.TruckId &&
                        !x.IsDeleted,
                    cancellationToken);

        if (truck is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        if (request.TripId.HasValue)
        {
            var tripExists =
                await _context.Trips
                    .AnyAsync(
                        x =>
                            x.Id ==
                            request.TripId.Value &&
                            !x.IsDeleted,
                        cancellationToken);

            if (!tripExists)
            {
                return Result<Guid>.Failure(
                    MessageHelper.NotFound(
                        EntityNames.Trip));
            }
        }

        var entity =
            TruckBreakdownFactory.Create(
                request.TruckId,
                request.TripId,
                request.BreakdownType,
                request.BreakdownDate,
                request.Location,
                request.Reason,
                request.RepairCost,
                request.DowntimeHours,
                request.Remarks,
                null);

        truck.ChangeStatus(
            TruckStatusEnum.Breakdown,
            null);

        await _context.TruckBreakdowns
            .AddAsync(
                entity,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result<Guid>.Ok(
            entity.Id,
            MessageHelper.Created(
                EntityNames.TruckBreakdown));
    }

    public async Task<Result<PagedResult<TruckBreakdownDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context.TruckBreakdowns
                .AsNoTracking()
                .Where(
                    x => !x.IsDeleted);

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var items =
            await query
                .Include(x => x.Truck)
                .Include(x => x.Trip)
                .OrderByDescending(
                    x => x.BreakdownDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ProjectTo<TruckBreakdownDto>(
                    _mapper.ConfigurationProvider)
                .ToListAsync(
                    cancellationToken);

        return Result<PagedResult<TruckBreakdownDto>>
    .Ok(
        new PagedResult<TruckBreakdownDto>
        {
            Items = items,
            TotalRecords = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        });
    }

    public async Task<Result<TruckBreakdownDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var item =
            await _context.TruckBreakdowns
                .AsNoTracking()
                .Include(x => x.Truck)
                .Include(x => x.Trip)
                .ProjectTo<TruckBreakdownDetailDto>(
                    _mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (item is null)
        {
            return Result<TruckBreakdownDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TruckBreakdown));
        }

        return Result<TruckBreakdownDetailDto>
            .Ok(item);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateTruckBreakdownRequest request,
            CancellationToken cancellationToken)
    {
        var entity =
            await _context.TruckBreakdowns
                .Include(x => x.Truck)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id &&
                        !x.IsDeleted,
                    cancellationToken);

        if (entity is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckBreakdown));
        }

        entity.Update(
            request.TripId,
            request.BreakdownType,
            request.BreakdownDate,
            request.Location,
            request.Reason,
            request.RepairCost,
            request.DowntimeHours,
            request.Remarks,
            null);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.TruckBreakdown));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var entity =
            await _context.TruckBreakdowns
                .Include(x => x.Truck)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id &&
                        !x.IsDeleted,
                    cancellationToken);

        if (entity is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckBreakdown));
        }

        entity.SoftDelete(null);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckBreakdown));
    }
}