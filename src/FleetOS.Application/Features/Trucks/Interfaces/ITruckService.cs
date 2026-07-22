using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Trucks.Interfaces;

public interface ITruckService
{
    Task<Result<Guid>>
        CreateAsync(
            CreateTruckRequest request,
            CancellationToken cancellationToken);

    Task<Result<PagedResult<TruckDto>>> GetAllAsync(
    PagedRequest request,
    CancellationToken cancellationToken);

    Task<Result<TruckDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdateTruckRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}
