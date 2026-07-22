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

public class TruckService : ITruckService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public TruckService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateTruckRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _context.Trucks
                .AnyAsync(
                    x => x.RegistrationNumber ==
                         request.RegistrationNumber,
                    cancellationToken);

        if (exists)
        {
            return Result<Guid>.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.TruckRegistrationNumber));
        }

        var truck =
            TruckFactory.Create(
                request.OwnershipType,
                request.TruckNumber,
                request.RegistrationNumber,
                request.ChassisNumber,
                request.EngineNumber,
                request.Manufacturer,
                request.Model,
                request.ManufacturingYear,
                request.FuelType,
                request.TruckCategory,
                request.CapacityTon,
                request.PurchaseDate,
                request.PurchasePrice);

        await _context.Trucks.AddAsync(
            truck,
            cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result<Guid>.Ok(
            truck.Id,
            MessageHelper.Created(
                EntityNames.Truck));
    }

    public async Task<Result<PagedResult<TruckDto>>> GetAllAsync(
    PagedRequest request,
    CancellationToken cancellationToken)
    {
        var query =
            _context.Trucks
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var trucks =
            await query
                .OrderBy(x => x.TruckNumber)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<List<TruckDto>>(trucks);

        var result =
            new PagedResult<TruckDto>
            {
                Items = items,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalRecords = totalRecords
            };

        return Result<PagedResult<TruckDto>>
            .Ok(result);
    }

    public async Task<Result<TruckDetailDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var truck =
            await _context.Trucks
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (truck is null)
        {
            return Result<TruckDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Truck));
        }

        var dto =
            _mapper.Map<TruckDetailDto>(truck);

        return Result<TruckDetailDto>
            .Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateTruckRequest request,
        CancellationToken cancellationToken)
    {
        var truck =
            await _context.Trucks
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (truck is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        var duplicate =
            await _context.Trucks
                .AnyAsync(
                    x =>
                        x.Id != id &&
                        x.RegistrationNumber ==
                        request.RegistrationNumber,
                    cancellationToken);

        if (duplicate)
        {
            return Result.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.TruckRegistrationNumber));
        }

        truck.Update(
            request.OwnershipType,
            request.TruckNumber,
            request.RegistrationNumber,
            request.ChassisNumber,
            request.EngineNumber,
            request.Manufacturer,
            request.Model,
            request.ManufacturingYear,
            request.FuelType,
            request.TruckCategory,
            request.CapacityTon,
            request.PurchaseDate,
            request.PurchasePrice);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Truck));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var truck =
            await _context.Trucks
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (truck is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        truck.SoftDelete();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Truck));
    }
}