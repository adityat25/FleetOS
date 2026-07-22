using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Shared.DTOs;
using FleetOS.Application.Features.Shared.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories.Shared;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Shared;

public class RouteService : IRouteService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public RouteService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateRouteRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _context.Routes
                .AnyAsync(
                    x =>
                        x.RouteCode ==
                        request.RouteCode,
                    cancellationToken);

        if (exists)
        {
            return Result<Guid>.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.Route));
        }

        var route =
            RouteFactory.Create(
                request.RouteCode,
                request.SourceLocation,
                request.DestinationLocation,
                request.DistanceKm);

        await _context.Routes
            .AddAsync(
                route,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result<Guid>.Ok(
            route.Id,
            MessageHelper.Created(
                EntityNames.Route));
    }

    public async Task<Result<PagedResult<RouteDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context.Routes
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var routes =
            await query
                .OrderBy(
                    x => x.RouteCode)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<RouteDto>>(
                routes);

        var result =
            new PagedResult<RouteDto>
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
            PagedResult<RouteDto>>
            .Ok(result);
    }

    public async Task<Result<RouteDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var route =
            await _context.Routes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (route is null)
        {
            return Result<RouteDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Route));
        }

        var dto =
            _mapper.Map<RouteDto>(
                route);

        return Result<RouteDto>
            .Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateRouteRequest request,
        CancellationToken cancellationToken)
    {
        var route =
            await _context.Routes
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (route is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Route));
        }

        route.Update(
            request.SourceLocation,
            request.DestinationLocation,
            request.DistanceKm);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Route));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var route =
            await _context.Routes
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (route is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Route));
        }

        route.MarkAsDeleted();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Route));
    }
}