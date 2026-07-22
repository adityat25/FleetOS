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

public class TripService : ITripService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public TripService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<TripDto>>
     CreateAsync(
         CreateTripRequest request,
         CancellationToken cancellationToken)
    {
        var customerExists =
            await _context.Customers
                .AnyAsync(
                    x =>
                        x.Id ==
                        request.CustomerId,
                    cancellationToken);

        if (!customerExists)
        {
            return Result<TripDto>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Customer));
        }

        var truck =
            await _context.Trucks
                .FirstOrDefaultAsync(
                    x =>
                        x.Id ==
                        request.TruckId,
                    cancellationToken);

        if (truck is null)
        {
            return Result<TripDto>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        if (truck.TruckStatus !=
            TruckStatusEnum.Available)
        {
            return Result<TripDto>.Failure(
                "Truck is not available.");
        }

        var driver =
            await _context.Drivers
                .FirstOrDefaultAsync(
                    x =>
                        x.Id ==
                        request.DriverId,
                    cancellationToken);

        if (driver is null)
        {
            return Result<TripDto>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        if (driver.DriverStatus !=
            DriverStatusEnum.Available)
        {
            return Result<TripDto>.Failure(
                "Driver is not available.");
        }

        var tripNumber =
            $"TRIP-{DateTime.UtcNow:yyyyMMddHHmmss}";

        var trip =
            TripFactory.Create(
                tripNumber,
                request.CustomerId,
                request.TruckId,
                request.DriverId,
                request.RouteId,
                request.SourceLocation,
                request.DestinationLocation,
                request.BookingDate,
                request.FreightAmount,
                request.LoadWeight,
                request.WeightUnit,
                request.TripType);

        await _context.Trips
            .AddAsync(
                trip,
                cancellationToken);

        await _context
            .TripStatusHistories
            .AddAsync(
                TripStatusHistoryFactory.Create(
                    trip.Id,
                    TripStatusEnum.Planned,
                    "Trip created"),
                cancellationToken);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result<TripDto>.Ok(
            _mapper.Map<TripDto>(
                trip),
            MessageHelper.Created(
                EntityNames.Trip));
    }


    public async Task<
    Result<PagedResult<TripDto>>>
    GetAllAsync(
        PagedRequest request,
        CancellationToken cancellationToken)
    {
        var query =
            _context.Trips
                .AsNoTracking()
                .Include(
                    x => x.Customer)
                .Include(
                    x => x.Driver)
                .Include(
                    x => x.Truck);

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var trips =
            await query
                .OrderByDescending(
                    x => x.CreatedAt)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<TripDto>>(
                    trips);

        var result =
            new PagedResult<TripDto>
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
            PagedResult<TripDto>>
            .Ok(result);
    }

    public async Task<
    Result<TripDetailDto>>
    GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .Include(
                    x => x.Customer)
                .Include(
                    x => x.Driver)
                .Include(
                    x => x.Truck)
                .Include(
                    x => x.Route)
                .Include(
                    x => x.FuelEntries)
                .Include(
                    x => x.TripExpenses)
                .Include(
                    x => x.StatusHistories)
                .Include(
                    x => x.Invoice)
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (trip is null)
        {
            return Result<
                TripDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Trip));
        }

        return Result<
            TripDetailDto>
            .Ok(
                _mapper.Map<
                    TripDetailDto>(
                        trip));
    }

    public async Task<Result>
    UpdateAsync(
        Guid id,
        UpdateTripRequest request,
        CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (trip is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        if (trip.TripStatus !=
            TripStatusEnum.Planned)
        {
            return Result.Failure(
                "Only planned trips can be updated.");
        }

        trip.Update(
            request.CustomerId,
            request.TruckId,
            request.DriverId,
            request.RouteId,
            request.SourceLocation,
            request.DestinationLocation,
            request.FreightAmount,
            request.LoadWeight,
            request.WeightUnit,
            request.TripType,
            request.Remarks);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Trip));
    }

    public async Task<Result>
    DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (trip is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        if (trip.TripStatus !=
            TripStatusEnum.Planned)
        {
            return Result.Failure(
                "Only planned trips can be deleted.");
        }

        trip.SoftDelete();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Trip));
    }

    public async Task<Result>
    StartTripAsync(
        Guid id,
        StartTripRequest request,
        CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (trip is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        if (trip.TripStatus !=
            TripStatusEnum.Planned)
        {
            return Result.Failure(
                "Trip already started.");
        }

        trip.StartTrip(
            request.StartOdometerHistoryId,
            request.ActualStartDate);

        await _context
            .TripStatusHistories
            .AddAsync(
                TripStatusHistoryFactory.Create(
                    trip.Id,
                    TripStatusEnum.InTransit,
                    "Trip started"),
                cancellationToken);

        var truck =
            await _context.Trucks
                .FirstAsync(
                    x => x.Id == trip.TruckId,
                    cancellationToken);

        truck.ChangeStatus(
            TruckStatusEnum.OnTrip);

        var driver =
            await _context.Drivers
                .FirstAsync(
                    x => x.Id == trip.DriverId,
                    cancellationToken);

        driver.ChangeStatus(
            DriverStatusEnum.OnTrip);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            "Trip started successfully.");
    }

    public async Task<Result>
        CompleteTripAsync(
            Guid id,
            CompleteTripRequest request,
            CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (trip is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        if (trip.TripStatus !=
            TripStatusEnum.InTransit)
        {
            return Result.Failure(
                "Trip is not in progress.");
        }

        trip.CompleteTrip(
            request.EndOdometerHistoryId,
            request.ActualEndDate,
            request.ActualDistanceKm,
            request.ActualFuelLiters,
            request.ActualTravelHours,
            request.ActualTollAmount);

        await _context
            .TripStatusHistories
            .AddAsync(
                TripStatusHistoryFactory.Create(
                    trip.Id,
                    TripStatusEnum.Completed,
                    "Trip completed"),
                cancellationToken);

        var truck =
            await _context.Trucks
                .FirstAsync(
                    x => x.Id == trip.TruckId,
                    cancellationToken);

        truck.ChangeStatus(
            TruckStatusEnum.Available);

        var driver =
            await _context.Drivers
                .FirstAsync(
                    x => x.Id == trip.DriverId,
                    cancellationToken);

        driver.ChangeStatus(
            DriverStatusEnum.Available);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            "Trip completed successfully.");
    }

    public async Task<Result>
        AddAdvanceAsync(
            Guid id,
            AddAdvanceRequest request,
            CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (trip is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        trip.AddAdvance(
            request.Amount);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            "Advance added successfully.");
    }

    public async Task<Result>
        CancelTripAsync(
            Guid id,
            CancelTripRequest request,
            CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (trip is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        if (trip.TripStatus ==
            TripStatusEnum.Completed)
        {
            return Result.Failure(
                "Completed trip cannot be cancelled.");
        }

        trip.Cancel(
            request.Remarks);

        await _context
            .TripStatusHistories
            .AddAsync(
                TripStatusHistoryFactory.Create(
                    trip.Id,
                    TripStatusEnum.Cancelled,
                    request.Remarks),
                cancellationToken);

        var truck =
            await _context.Trucks
                .FirstAsync(
                    x => x.Id == trip.TruckId,
                    cancellationToken);

        truck.ChangeStatus(
            TruckStatusEnum.Available);

        var driver =
            await _context.Drivers
                .FirstAsync(
                    x => x.Id == trip.DriverId,
                    cancellationToken);

        driver.ChangeStatus(
            DriverStatusEnum.Available);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            "Trip cancelled successfully.");
    }
}