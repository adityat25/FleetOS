using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using FleetOS.Domain.Factories.Trips;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trips;

public sealed class FuelEntryService
    : IFuelEntryService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public FuelEntryService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<FuelEntryDto>>
        CreateAsync(
            CreateFuelEntryRequest request,
            CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x => x.Id == request.TripId,
                    cancellationToken);

        if (trip is null)
        {
            return Result<FuelEntryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Trip));
        }

        var truck =
            await _context.Trucks
                .FirstOrDefaultAsync(
                    x => x.Id == request.TruckId,
                    cancellationToken);

        if (truck is null)
        {
            return Result<FuelEntryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Truck));
        }

        var driver =
            await _context.Drivers
                .FirstOrDefaultAsync(
                    x => x.Id == request.DriverId,
                    cancellationToken);

        if (driver is null)
        {
            return Result<FuelEntryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Driver));
        }

        if (trip.TripStatus ==
            TripStatusEnum.Cancelled)
        {
            return Result<FuelEntryDto>
                .Failure(
                    "Cannot add fuel entry to cancelled trip.");
        }

        var fuelEntry =
            FuelEntryFactory.Create(
                request.TripId,
                request.TruckId,
                request.DriverId,
                request.TruckOdometerHistoryId,
                request.FuelDate,
                request.FuelStationName,
                request.FuelStationLocation,
                request.QuantityLiters,
                request.RatePerLiter,
                request.PaymentMode,
                request.ReferenceNumber,
                request.Remarks);

        await _context.FuelEntries
            .AddAsync(
                fuelEntry,
                cancellationToken);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        fuelEntry =
            await _context
                .FuelEntries
                .Include(x => x.Trip)
                .Include(x => x.Truck)
                .Include(x => x.Driver)
                .FirstAsync(
                    x => x.Id == fuelEntry.Id,
                    cancellationToken);

        return Result<FuelEntryDto>
            .Ok(
                _mapper.Map<FuelEntryDto>(
                    fuelEntry),
                MessageHelper.Created(
                    EntityNames.FuelEntry));
    }

    public async Task<
        Result<PagedResult<FuelEntryDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context.FuelEntries
                .AsNoTracking()
                .Include(x => x.Trip)
                .Include(x => x.Truck)
                .Include(x => x.Driver);

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var fuelEntries =
            await query
                .OrderByDescending(
                    x => x.FuelDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<FuelEntryDto>>(
                fuelEntries);

        return Result<
            PagedResult<FuelEntryDto>>
            .Ok(
                new PagedResult<
                    FuelEntryDto>
                {
                    Items = items,
                    PageNumber =
                        request.PageNumber,
                    PageSize =
                        request.PageSize,
                    TotalRecords =
                        totalRecords
                });
    }

    public async Task<
        Result<FuelEntryDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var fuelEntry =
            await _context
                .FuelEntries
                .Include(x => x.Trip)
                .Include(x => x.Truck)
                .Include(x => x.Driver)
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (fuelEntry is null)
        {
            return Result<
                FuelEntryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.FuelEntry));
        }

        return Result<
            FuelEntryDto>
            .Ok(
                _mapper.Map<
                    FuelEntryDto>(
                    fuelEntry));
    }

    public async Task<
        Result<List<FuelEntryDto>>>
        GetByTripIdAsync(
            Guid tripId,
            CancellationToken cancellationToken)
    {
        var fuelEntries =
            await _context
                .FuelEntries
                .AsNoTracking()
                .Include(x => x.Trip)
                .Include(x => x.Truck)
                .Include(x => x.Driver)
                .Where(
                    x => x.TripId ==
                         tripId)
                .OrderByDescending(
                    x => x.FuelDate)
                .ToListAsync(
                    cancellationToken);

        return Result<
            List<FuelEntryDto>>
            .Ok(
                _mapper.Map<
                    List<FuelEntryDto>>(
                    fuelEntries));
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateFuelEntryRequest request,
            CancellationToken cancellationToken)
    {
        var fuelEntry =
            await _context
                .FuelEntries
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (fuelEntry is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.FuelEntry));
        }

        fuelEntry.Update(
            request.TruckOdometerHistoryId,
            request.FuelDate,
            request.FuelStationName,
            request.FuelStationLocation,
            request.QuantityLiters,
            request.RatePerLiter,
            request.PaymentMode,
            request.ReferenceNumber,
            request.Remarks);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.FuelEntry));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var fuelEntry =
            await _context
                .FuelEntries
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (fuelEntry is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.FuelEntry));
        }

        fuelEntry.SoftDelete();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.FuelEntry));
    }
}