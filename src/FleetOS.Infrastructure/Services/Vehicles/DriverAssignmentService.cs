using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

public class DriverAssignmentService
    : IDriverAssignmentService
{
    private readonly IRepository<Driver> _drivers;
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IDriverAssignmentRepository _driverAssignmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public DriverAssignmentService(
        IRepository<Driver> drivers,
        IRepository<Vehicle> vehicles,
        IDriverAssignmentRepository driverAssignmentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _drivers = drivers;
        _vehicles = vehicles;
        _driverAssignmentRepository = driverAssignmentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateDriverAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var driver = await _drivers.GetReadOnlyByIdAsync(request.DriverId, cancellationToken);
        if (driver is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        var vehicle = await _vehicles.GetReadOnlyByIdAsync(request.VehicleId, cancellationToken);

        if (vehicle is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Vehicle));
        }

        if (!driver.IsActive || driver.DriverStatus is DriverStatusEnum.Inactive or DriverStatusEnum.Terminated)
            return Result<Guid>.Failure("Choose an active driver.");
        if (!vehicle.IsActive || vehicle.VehicleStatus is VehicleStatusEnum.Inactive or VehicleStatusEnum.Sold)
            return Result<Guid>.Failure("Choose an active vehicle.");

        if (vehicle.IsTowable)
            return Result<Guid>.Failure("A driver can only be assigned to a powered vehicle.");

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

        var vehicleAlreadyAssigned =
            await _driverAssignmentRepository.ExistsAsync(
                    x =>
                        x.VehicleId == request.VehicleId &&
                        x.IsCurrent,
                    cancellationToken);

        if (vehicleAlreadyAssigned)
        {
            return Result<Guid>.Failure(
                "Vehicle already has an active driver.");
        }

        var assignment =
            new DriverAssignment(
                request.DriverId,
                request.VehicleId,
                request.AssignedDate,
                request.Remarks);

        await _driverAssignmentRepository.AddAsync(assignment, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Result<Guid>.Failure("The driver or vehicle already has an active assignment.");
        }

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
