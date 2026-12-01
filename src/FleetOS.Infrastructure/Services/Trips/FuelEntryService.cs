using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Trips;

public sealed class FuelEntryService
    : IFuelEntryService
{
    private readonly IRepository<Trip> _trips;
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IRepository<Driver> _drivers;
    private readonly IFuelEntryRepository _fuelEntryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public FuelEntryService(
        IRepository<Trip> trips,
        IRepository<Vehicle> vehicles,
        IRepository<Driver> drivers,
        IFuelEntryRepository fuelEntryRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trips = trips;
        _vehicles = vehicles;
        _drivers = drivers;
        _fuelEntryRepository = fuelEntryRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<FuelEntryDto>>
        CreateAsync(
            CreateFuelEntryRequest request,
            CancellationToken cancellationToken)
    {
        var trip =
            await _trips.GetByIdAsync(request.TripId, cancellationToken);

        if (trip is null)
        {
            return Result<FuelEntryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Trip));
        }

        var vehicle =
            await _vehicles.GetByIdAsync(request.VehicleId, cancellationToken);

        if (vehicle is null)
        {
            return Result<FuelEntryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Vehicle));
        }

        if (!vehicle.UsesFuel || trip.VehicleId != vehicle.Id)
            return Result<FuelEntryDto>.Failure("Fuel entries must belong to the trip's powered vehicle with a recorded fuel type.");

        var driver =
            await _drivers.GetByIdAsync(request.DriverId, cancellationToken);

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
            new FuelEntry(
                request.TripId,
                request.VehicleId,
                request.DriverId,
                request.VehicleOdometerHistoryId,
                request.FuelDate,
                request.FuelStationName,
                request.FuelStationLocation,
                request.QuantityLiters,
                request.RatePerLiter,
                request.PaymentMode,
                request.ReferenceNumber,
                request.Remarks);

        await _fuelEntryRepository.AddAsync(fuelEntry, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        fuelEntry =
            await _fuelEntryRepository.GetRequiredWithDetailsAsync(fuelEntry.Id, cancellationToken);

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
        var page = await _fuelEntryRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<FuelEntryDto>>(
                page.Items);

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
                        page.TotalRecords
                });
    }

    public async Task<
        Result<FuelEntryDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var fuelEntry =
            await _fuelEntryRepository.GetDetailsAsync(id, cancellationToken);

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
            await _fuelEntryRepository.ListByTripAsync(tripId, cancellationToken);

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
            await _fuelEntryRepository.GetByIdAsync(id, cancellationToken);

        if (fuelEntry is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.FuelEntry));
        }

        fuelEntry.Update(
            request.VehicleOdometerHistoryId,
            request.FuelDate,
            request.FuelStationName,
            request.FuelStationLocation,
            request.QuantityLiters,
            request.RatePerLiter,
            request.PaymentMode,
            request.ReferenceNumber,
            request.Remarks);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _fuelEntryRepository.GetByIdAsync(id, cancellationToken);

        if (fuelEntry is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.FuelEntry));
        }

        fuelEntry.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.FuelEntry));
    }
}
