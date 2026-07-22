using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.TruckOdometers.DTOs;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trucks;

public sealed class TruckOdometerService
    : ITruckOdometerService
{
    private readonly FleetDbContext _context;

    private readonly IMapper _mapper;

    public TruckOdometerService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateTruckOdometerRequest request,
            CancellationToken cancellationToken)
    {
        var truck =
            await _context.Trucks
                .FirstOrDefaultAsync(
                    x =>
                        x.Id ==
                        request.TruckId,
                    cancellationToken);

        if (truck is null)
        {
            return Result<Guid>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Truck));
        }

        var lastReading =
            await _context
                .TruckOdometerHistories
                .Where(
                    x =>
                        x.TruckId ==
                        request.TruckId)
                .OrderByDescending(
                    x =>
                        x.ReadingDate)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (lastReading is not null &&
            request.OdometerReading <
            lastReading.OdometerReading)
        {
            return Result<Guid>
                .Failure(
                    "Odometer reading cannot be less than previous reading.");
        }

        var odometer =
     TruckOdometerHistoryFactory
         .Create(
             request.TruckId,
             request.ReadingDate,
             request.OdometerReading,
             request.SourceType,
             request.Remarks,
             null);

        await _context
            .TruckOdometerHistories
            .AddAsync(
                odometer,
                cancellationToken);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result<Guid>.Ok(
            odometer.Id,
            MessageHelper.Created(
                EntityNames.TruckOdometer));
    }

    public async Task<
        Result<
            PagedResult<
                TruckOdometerDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context
                .TruckOdometerHistories
                .AsNoTracking()
                .Include(
                    x => x.Truck);

        var totalRecords =
            await query
                .CountAsync(
                    cancellationToken);

        var entities =
            await query
                .OrderByDescending(
                    x =>
                        x.ReadingDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<
                    TruckOdometerDto>>(
                        entities);

        var result =
            new PagedResult<
                TruckOdometerDto>
            {
                Items = items,
                PageNumber =
                    request.PageNumber,
                PageSize =
                    request.PageSize,
                TotalRecords =
                    totalRecords
            };

        return Result<
            PagedResult<
                TruckOdometerDto>>
            .Ok(result);
    }

    public async Task<
        Result<
            TruckOdometerDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var entity =
            await _context
                .TruckOdometerHistories
                .AsNoTracking()
                .Include(
                    x => x.Truck)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (entity is null)
        {
            return Result<
                TruckOdometerDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TruckOdometer));
        }

        var dto =
            _mapper.Map<
                TruckOdometerDetailDto>(
                    entity);

        return Result<
            TruckOdometerDetailDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateTruckOdometerRequest request,
            CancellationToken cancellationToken)
    {
        var entity =
            await _context
                .TruckOdometerHistories
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (entity is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TruckOdometer));
        }

        var lastReading =
            await _context
                .TruckOdometerHistories
                .Where(
                    x =>
                        x.TruckId ==
                        entity.TruckId &&
                        x.Id != id)
                .OrderByDescending(
                    x =>
                        x.ReadingDate)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (lastReading is not null &&
            request.OdometerReading <
            lastReading.OdometerReading)
        {
            return Result
                .Failure(
                    "Odometer reading cannot be less than previous reading.");
        }

        entity.Update(
            request.ReadingDate,
            request.OdometerReading,
            request.SourceType,
            request.Remarks,
            null);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.TruckOdometer));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var entity =
            await _context
                .TruckOdometerHistories
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (entity is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TruckOdometer));
        }

        entity.SoftDelete();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckOdometer));
    }
}