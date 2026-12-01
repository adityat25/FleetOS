using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Vehicles;

public sealed class VehicleBreakdownService
    : IVehicleBreakdownService
{
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IRepository<Trip> _trips;
    private readonly IVehicleBreakdownRepository _vehicleBreakdownRepository;
    private readonly IUnitOfWork _unitOfWork;

    public VehicleBreakdownService(
        IRepository<Vehicle> vehicles,
        IRepository<Trip> trips,
        IVehicleBreakdownRepository vehicleBreakdownRepository,
        IUnitOfWork unitOfWork)
    {
        _vehicles = vehicles;
        _trips = trips;
        _vehicleBreakdownRepository = vehicleBreakdownRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateVehicleBreakdownRequest request,
            CancellationToken cancellationToken)
    {
        var vehicle =
            await _vehicles.FindAsync(
                    x =>
                        x.Id == request.VehicleId &&
                        !x.IsDeleted,
                    cancellationToken);

        if (vehicle is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Vehicle));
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
            new VehicleBreakdown(
                request.VehicleId,
                request.TripId,
                request.BreakdownType,
                request.BreakdownDate,
                request.Location,
                request.Reason,
                request.RepairCost,
                request.DowntimeHours,
                request.Remarks,
                null);

        vehicle.ChangeStatus(
            VehicleStatusEnum.Breakdown,
            null);

        await _vehicleBreakdownRepository.AddAsync(entity, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            entity.Id,
            MessageHelper.Created(
                EntityNames.VehicleBreakdown));
    }

    public async Task<Result<PagedResult<VehicleBreakdownDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _vehicleBreakdownRepository.GetPageAsync(request, cancellationToken);
        return Result<PagedResult<VehicleBreakdownDto>>.Ok(page);
    }

    public async Task<Result<VehicleBreakdownDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var item =
            await _vehicleBreakdownRepository.GetDetailsAsync(id, cancellationToken);

        if (item is null)
        {
            return Result<VehicleBreakdownDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.VehicleBreakdown));
        }

        return Result<VehicleBreakdownDetailDto>
            .Ok(item);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateVehicleBreakdownRequest request,
            CancellationToken cancellationToken)
    {
        var entity =
            await _vehicleBreakdownRepository.GetWithVehicleAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleBreakdown));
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
                EntityNames.VehicleBreakdown));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var entity =
            await _vehicleBreakdownRepository.GetWithVehicleAsync(id, cancellationToken);

        if (entity is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleBreakdown));
        }

        entity.SoftDelete(null);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.VehicleBreakdown));
    }
}