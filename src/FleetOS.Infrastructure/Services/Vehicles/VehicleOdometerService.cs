using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.VehicleOdometers.DTOs;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Infrastructure.Services.Vehicles;

public sealed class VehicleOdometerService
    : IVehicleOdometerService
{
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IVehicleOdometerHistoryRepository _vehicleOdometerHistoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    private readonly IMapper _mapper;

    public VehicleOdometerService(
        IRepository<Vehicle> vehicles,
        IVehicleOdometerHistoryRepository vehicleOdometerHistoryRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _vehicles = vehicles;
        _vehicleOdometerHistoryRepository = vehicleOdometerHistoryRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateVehicleOdometerRequest request,
            CancellationToken cancellationToken)
    {
        var vehicle =
            await _vehicles.GetByIdAsync(request.VehicleId, cancellationToken);

        if (vehicle is null)
        {
            return Result<Guid>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Vehicle));
        }

        var lastReading =
            await _vehicleOdometerHistoryRepository.GetLatestForVehicleAsync(request.VehicleId, cancellationToken);

        if (lastReading is not null &&
            request.OdometerReading <
            lastReading.OdometerReading)
        {
            return Result<Guid>
                .Failure(
                    "Odometer reading cannot be less than previous reading.");
        }

        var odometer =
     new VehicleOdometerHistory(
             request.VehicleId,
             request.ReadingDate,
             request.OdometerReading,
             request.SourceType,
             request.Remarks,
             null);

        await _vehicleOdometerHistoryRepository.AddAsync(odometer, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            odometer.Id,
            MessageHelper.Created(
                EntityNames.VehicleOdometer));
    }

    public async Task<
        Result<
            PagedResult<
                VehicleOdometerDto>>>
        GetAllAsync(
            VehicleOdometerQuery request,
            CancellationToken cancellationToken)
    {
        var page = await _vehicleOdometerHistoryRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<
                    VehicleOdometerDto>>(
                        page.Items);

        var result =
            new PagedResult<
                VehicleOdometerDto>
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
            PagedResult<
                VehicleOdometerDto>>
            .Ok(result);
    }

    public async Task<
        Result<
            VehicleOdometerDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var entity =
            await _vehicleOdometerHistoryRepository.GetDetailsAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result<
                VehicleOdometerDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.VehicleOdometer));
        }

        var dto =
            _mapper.Map<
                VehicleOdometerDetailDto>(
                    entity);

        return Result<
            VehicleOdometerDetailDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateVehicleOdometerRequest request,
            CancellationToken cancellationToken)
    {
        var entity =
            await _vehicleOdometerHistoryRepository.GetByIdAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.VehicleOdometer));
        }

        var lastReading =
            await _vehicleOdometerHistoryRepository.GetLatestOtherReadingAsync(entity.VehicleId, id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.VehicleOdometer));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var entity =
            await _vehicleOdometerHistoryRepository.GetByIdAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.VehicleOdometer));
        }

        entity.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.VehicleOdometer));
    }
}
