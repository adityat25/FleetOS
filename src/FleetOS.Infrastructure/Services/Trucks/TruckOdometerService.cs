using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.TruckOdometers.DTOs;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Infrastructure.Services.Trucks;

public sealed class TruckOdometerService
    : ITruckOdometerService
{
    private readonly IRepository<Truck> _trucks;
    private readonly ITruckOdometerHistoryRepository _truckOdometerHistoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    private readonly IMapper _mapper;

    public TruckOdometerService(
        IRepository<Truck> trucks,
        ITruckOdometerHistoryRepository truckOdometerHistoryRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trucks = trucks;
        _truckOdometerHistoryRepository = truckOdometerHistoryRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateTruckOdometerRequest request,
            CancellationToken cancellationToken)
    {
        var truck =
            await _trucks.GetByIdAsync(request.TruckId, cancellationToken);

        if (truck is null)
        {
            return Result<Guid>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Truck));
        }

        var lastReading =
            await _truckOdometerHistoryRepository.GetLatestForTruckAsync(request.TruckId, cancellationToken);

        if (lastReading is not null &&
            request.OdometerReading <
            lastReading.OdometerReading)
        {
            return Result<Guid>
                .Failure(
                    "Odometer reading cannot be less than previous reading.");
        }

        var odometer =
     new TruckOdometerHistory(
             request.TruckId,
             request.ReadingDate,
             request.OdometerReading,
             request.SourceType,
             request.Remarks,
             null);

        await _truckOdometerHistoryRepository.AddAsync(odometer, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _truckOdometerHistoryRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<
                    TruckOdometerDto>>(
                        page.Items);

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
                    page.TotalRecords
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
            await _truckOdometerHistoryRepository.GetDetailsAsync(id, cancellationToken);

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
            await _truckOdometerHistoryRepository.GetByIdAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TruckOdometer));
        }

        var lastReading =
            await _truckOdometerHistoryRepository.GetLatestOtherReadingAsync(entity.TruckId, id, cancellationToken);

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
                EntityNames.TruckOdometer));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var entity =
            await _truckOdometerHistoryRepository.GetByIdAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TruckOdometer));
        }

        entity.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckOdometer));
    }
}