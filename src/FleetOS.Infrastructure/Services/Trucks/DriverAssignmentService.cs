using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Infrastructure.Services;

public class DriverAssignmentService
    : IDriverAssignmentService
{
    private readonly IRepository<Driver> _drivers;
    private readonly IRepository<Truck> _trucks;
    private readonly IDriverAssignmentRepository _driverAssignmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public DriverAssignmentService(
        IRepository<Driver> drivers,
        IRepository<Truck> trucks,
        IDriverAssignmentRepository driverAssignmentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _drivers = drivers;
        _trucks = trucks;
        _driverAssignmentRepository = driverAssignmentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateDriverAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var driverExists =
            await _drivers.ExistsAsync(
                    x => x.Id == request.DriverId,
                    cancellationToken);

        if (!driverExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        var truckExists =
            await _trucks.ExistsAsync(
                    x => x.Id == request.TruckId,
                    cancellationToken);

        if (!truckExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        var driverAlreadyAssigned =
            await _driverAssignmentRepository.ExistsAsync(
                    x =>
                        x.DriverId == request.DriverId &&
                        x.IsCurrent,
                    cancellationToken);

        if (driverAlreadyAssigned)
        {
            return Result<Guid>.Failure(
                "Driver is already assigned.");
        }

        var truckAlreadyAssigned =
            await _driverAssignmentRepository.ExistsAsync(
                    x =>
                        x.TruckId == request.TruckId &&
                        x.IsCurrent,
                    cancellationToken);

        if (truckAlreadyAssigned)
        {
            return Result<Guid>.Failure(
                "Truck already has an active driver.");
        }

        var assignment =
            new DriverAssignment(
                request.DriverId,
                request.TruckId,
                request.AssignedDate,
                request.Remarks);

        await _driverAssignmentRepository.AddAsync(assignment, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            assignment.Id,
            MessageHelper.Created(
                EntityNames.DriverAssignment));
    }

    public async Task<Result<PagedResult<DriverAssignmentDto>>>
     GetAllAsync(
         PagedRequest request,
         CancellationToken cancellationToken)
    {
        var page = await _driverAssignmentRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<DriverAssignmentDto>>(
                page.Items);

        var result =
            new PagedResult<DriverAssignmentDto>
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
            PagedResult<DriverAssignmentDto>>
            .Ok(result);
    }

    public async Task<Result<DriverAssignmentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var assignment =
            await _driverAssignmentRepository.GetDetailsAsync(id, cancellationToken);

        if (assignment is null)
        {
            return Result<
                DriverAssignmentDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.DriverAssignment));
        }

        var dto =
            _mapper.Map<
                DriverAssignmentDto>(
                assignment);

        return Result<
            DriverAssignmentDto>
            .Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateDriverAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var assignment =
            await _driverAssignmentRepository.GetByIdAsync(id, cancellationToken);

        if (assignment is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.DriverAssignment));
        }

        if (request.ReleasedDate.HasValue)
        {
            assignment.Release(
                request.ReleasedDate.Value,
                request.Remarks);
        }
        else
        {
            assignment.UpdateRemarks(
                request.Remarks);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.DriverAssignment));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var assignment =
            await _driverAssignmentRepository.GetByIdAsync(id, cancellationToken);

        if (assignment is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.DriverAssignment));
        }

        assignment.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.DriverAssignment));
    }
}