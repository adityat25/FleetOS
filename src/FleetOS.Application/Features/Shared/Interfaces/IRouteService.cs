using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Shared.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Shared.Interfaces;

public interface IRouteService
{
    Task<Result<Guid>> CreateAsync(
        CreateRouteRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<RouteDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<RouteDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        UpdateRouteRequest request,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
