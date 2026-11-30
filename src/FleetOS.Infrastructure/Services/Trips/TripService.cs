using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Trips;

public class TripService : ITripService
{
    private readonly IRepository<Customer> _customers;
    private readonly IRepository<Truck> _trucks;
    private readonly IRepository<Driver> _drivers;
    private readonly IRepository<TripStatusHistory> _tripStatusHistories;
    private readonly ITripRepository _tripRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public TripService(
        IRepository<Customer> customers,
        IRepository<Truck> trucks,
        IRepository<Driver> drivers,
        IRepository<TripStatusHistory> tripStatusHistories,
        ITripRepository tripRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _customers = customers;
        _trucks = trucks;
        _drivers = drivers;
        _tripStatusHistories = tripStatusHistories;
        _tripRepository = tripRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<TripDto>>
     CreateAsync(
         CreateTripRequest request,
         CancellationToken cancellationToken)
    {
        var customerExists =
            await _customers.ExistsAsync(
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
            await _trucks.GetByIdAsync(request.TruckId, cancellationToken);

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
            await _drivers.GetByIdAsync(request.DriverId, cancellationToken);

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
            new Trip(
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

        await _tripRepository.AddAsync(trip, cancellationToken);

        await _tripStatusHistories.AddAsync(
                new TripStatusHistory(
                    trip.Id,
                    TripStatusEnum.Planned,
                    "Trip created"),
                cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _tripRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<TripDto>>(
                    page.Items);

        var result =
            new PagedResult<TripDto>
            {
                Items = items,
                PageNumber =
                    request.PageNumber,
                PageSize =
                    request.PageSize,
                TotalRecords =
                    page.TotalRecords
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
            await _tripRepository.GetDetailsAsync(id, cancellationToken);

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
            await _tripRepository.GetByIdAsync(id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _tripRepository.GetByIdAsync(id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _tripRepository.GetByIdAsync(id, cancellationToken);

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

        await _tripStatusHistories.AddAsync(
                new TripStatusHistory(
                    trip.Id,
                    TripStatusEnum.InTransit,
                    "Trip started"),
                cancellationToken);

        var truck =
            await _trucks.GetRequiredByIdAsync(trip.TruckId, cancellationToken);

        truck.ChangeStatus(
            TruckStatusEnum.OnTrip);

        var driver =
            await _drivers.GetRequiredByIdAsync(trip.DriverId, cancellationToken);

        driver.ChangeStatus(
            DriverStatusEnum.OnTrip);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _tripRepository.GetByIdAsync(id, cancellationToken);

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

        await _tripStatusHistories.AddAsync(
                new TripStatusHistory(
                    trip.Id,
                    TripStatusEnum.Completed,
                    "Trip completed"),
                cancellationToken);

        var truck =
            await _trucks.GetRequiredByIdAsync(trip.TruckId, cancellationToken);

        truck.ChangeStatus(
            TruckStatusEnum.Available);

        var driver =
            await _drivers.GetRequiredByIdAsync(trip.DriverId, cancellationToken);

        driver.ChangeStatus(
            DriverStatusEnum.Available);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _tripRepository.GetByIdAsync(id, cancellationToken);

        if (trip is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        trip.AddAdvance(
            request.Amount);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _tripRepository.GetByIdAsync(id, cancellationToken);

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

        await _tripStatusHistories.AddAsync(
                new TripStatusHistory(
                    trip.Id,
                    TripStatusEnum.Cancelled,
                    request.Remarks),
                cancellationToken);

        var truck =
            await _trucks.GetRequiredByIdAsync(trip.TruckId, cancellationToken);

        truck.ChangeStatus(
            TruckStatusEnum.Available);

        var driver =
            await _drivers.GetRequiredByIdAsync(trip.DriverId, cancellationToken);

        driver.ChangeStatus(
            DriverStatusEnum.Available);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            "Trip cancelled successfully.");
    }
}