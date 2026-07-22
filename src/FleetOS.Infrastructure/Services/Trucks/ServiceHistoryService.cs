using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trucks;

public class ServiceHistoryService
    : IServiceHistoryService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public ServiceHistoryService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateServiceHistoryRequest request,
        CancellationToken cancellationToken)
    {
        var truckExists =
            await _context.Trucks
                .AnyAsync(
                    x =>
                        x.Id ==
                        request.TruckId,
                    cancellationToken);

        if (!truckExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        if (request.TruckOdometerHistoryId
            .HasValue)
        {
            var odometerExists =
                await _context
                    .TruckOdometerHistories
                    .AnyAsync(
                        x =>
                            x.Id ==
                            request
                                .TruckOdometerHistoryId,
                        cancellationToken);

            if (!odometerExists)
            {
                return Result<Guid>
                    .Failure(
                        "Truck odometer history not found.");
            }
        }

        var service =
            ServiceHistoryFactory
                .Create(
                    request.TruckId,
                    request.TruckOdometerHistoryId,
                    request.ServiceDate,
                    request.ServiceType,
                    request.VendorName,
                    request.Description,
                    request.ServiceCost,
                    request.NextServiceDate,
                    request.NextServiceKm,
                    request.InvoiceNumber,
                    request.Remarks);

        await _context
            .ServiceHistories
            .AddAsync(
                service,
                cancellationToken);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result<Guid>.Ok(
            service.Id,
            MessageHelper.Created(
                EntityNames.ServiceHistory));
    }

    public async Task<
        Result<
            PagedResult<
                ServiceHistoryDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context
                .ServiceHistories
                .Include(
                    x => x.Truck)
                .Include(
                    x => x.TruckOdometerHistory)
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var services =
            await query
                .OrderByDescending(
                    x =>
                        x.ServiceDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<
                    ServiceHistoryDto>>(
                services);

        var result =
            new PagedResult<
                ServiceHistoryDto>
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
            PagedResult<
                ServiceHistoryDto>>
            .Ok(result);
    }

    public async Task<
        Result<
            ServiceHistoryDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var service =
            await _context
                .ServiceHistories
                .Include(
                    x => x.Truck)
                .Include(
                    x =>
                        x.TruckOdometerHistory)
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (service is null)
        {
            return Result<
                ServiceHistoryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.ServiceHistory));
        }

        var dto =
            _mapper.Map<
                ServiceHistoryDto>(
                service);

        return Result<
            ServiceHistoryDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateServiceHistoryRequest request,
            CancellationToken cancellationToken)
    {
        var service =
            await _context
                .ServiceHistories
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (service is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.ServiceHistory));
        }

        service.Update(
            request.TruckOdometerHistoryId,
            request.ServiceDate,
            request.ServiceType,
            request.VendorName,
            request.Description,
            request.ServiceCost,
            request.NextServiceDate,
            request.NextServiceKm,
            request.InvoiceNumber,
            request.Remarks);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.ServiceHistory));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var service =
            await _context
                .ServiceHistories
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (service is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.ServiceHistory));
        }

        service.SoftDelete();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.ServiceHistory));
    }
}