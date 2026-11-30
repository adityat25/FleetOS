using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Trucks;

public sealed class TruckBreakdownService
    : ITruckBreakdownService
{
    private readonly IRepository<Truck> _trucks;
    private readonly IRepository<Trip> _trips;
    private readonly ITruckBreakdownRepository _truckBreakdownRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TruckBreakdownService(
        IRepository<Truck> trucks,
        IRepository<Trip> trips,
        ITruckBreakdownRepository truckBreakdownRepository,
        IUnitOfWork unitOfWork)
    {
        _trucks = trucks;
        _trips = trips;
        _truckBreakdownRepository = truckBreakdownRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateTruckBreakdownRequest request,
            CancellationToken cancellationToken)
    {
        var truck =
            await _trucks.FindAsync(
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
                await _trips.ExistsAsync(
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
            new TruckBreakdown(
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

        await _truckBreakdownRepository.AddAsync(entity, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _truckBreakdownRepository.GetPageAsync(request, cancellationToken);
        return Result<PagedResult<TruckBreakdownDto>>.Ok(page);
    }

    public async Task<Result<TruckBreakdownDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var item =
            await _truckBreakdownRepository.GetDetailsAsync(id, cancellationToken);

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
            await _truckBreakdownRepository.GetWithTruckAsync(id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _truckBreakdownRepository.GetWithTruckAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckBreakdown));
        }

        entity.SoftDelete(null);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckBreakdown));
    }
}