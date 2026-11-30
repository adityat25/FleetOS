using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Shared.DTOs;
using FleetOS.Application.Features.Shared.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Shared;

namespace FleetOS.Infrastructure.Services.Shared;

public class RouteService : IRouteService
{
    private readonly IRepository<Route> _routes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public RouteService(
        IRepository<Route> routes,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _routes = routes;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateRouteRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _routes.ExistsAsync(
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
            new Route(
                request.RouteCode,
                request.SourceLocation,
                request.DestinationLocation,
                request.DistanceKm);

        await _routes.AddAsync(route, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _routes.GetPageAsync(request, x => x.RouteCode, cancellationToken);

        var items =
            _mapper.Map<
                List<RouteDto>>(
                page.Items);

        var result =
            new PagedResult<RouteDto>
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
            PagedResult<RouteDto>>
            .Ok(result);
    }

    public async Task<Result<RouteDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var route =
            await _routes.GetReadOnlyByIdAsync(id, cancellationToken);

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
            await _routes.GetByIdAsync(id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Route));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var route =
            await _routes.GetByIdAsync(id, cancellationToken);

        if (route is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Route));
        }

        route.MarkAsDeleted();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Route));
    }
}