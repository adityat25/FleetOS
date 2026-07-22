using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

public class DriverAssignmentService
    : IDriverAssignmentService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public DriverAssignmentService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateDriverAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var driverExists =
            await _context.Drivers
                .AnyAsync(
                    x => x.Id == request.DriverId,
                    cancellationToken);

        if (!driverExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        var truckExists =
            await _context.Trucks
                .AnyAsync(
                    x => x.Id == request.TruckId,
                    cancellationToken);

        if (!truckExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        var driverAlreadyAssigned =
            await _context.DriverAssignments
                .AnyAsync(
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
            await _context.DriverAssignments
                .AnyAsync(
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
            DriverAssignmentFactory.Create(
                request.DriverId,
                request.TruckId,
                request.AssignedDate,
                request.Remarks);

        await _context.DriverAssignments
            .AddAsync(
                assignment,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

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
        var query =
            _context.DriverAssignments
                .AsNoTracking()
                .Include(x => x.Driver)
                .Include(x => x.Truck);

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var assignments =
            await query
                .OrderByDescending(
                    x => x.AssignedDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<DriverAssignmentDto>>(
                assignments);

        var result =
            new PagedResult<DriverAssignmentDto>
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
            PagedResult<DriverAssignmentDto>>
            .Ok(result);
    }

    public async Task<Result<DriverAssignmentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var assignment =
            await _context.DriverAssignments
                .AsNoTracking()
                .Include(x => x.Driver)
                .Include(x => x.Truck)
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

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
            await _context.DriverAssignments
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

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

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.DriverAssignment));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var assignment =
            await _context.DriverAssignments
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (assignment is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.DriverAssignment));
        }

        assignment.SoftDelete();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.DriverAssignment));
    }
}