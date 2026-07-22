using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Trucks.Interfaces;

public interface ITruckBreakdownService
{
    Task<Result<Guid>>
        CreateAsync(
            CreateTruckBreakdownRequest request,
            CancellationToken cancellationToken);

    Task<Result<PagedResult<TruckBreakdownDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<TruckBreakdownDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdateTruckBreakdownRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}
