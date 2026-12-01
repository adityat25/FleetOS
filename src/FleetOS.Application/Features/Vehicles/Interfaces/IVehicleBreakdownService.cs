using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IVehicleBreakdownService
{
    Task<Result<Guid>>
        CreateAsync(
            CreateVehicleBreakdownRequest request,
            CancellationToken cancellationToken);

    Task<Result<PagedResult<VehicleBreakdownDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<VehicleBreakdownDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdateVehicleBreakdownRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}
