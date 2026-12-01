using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IServiceHistoryService
{
    Task<Result<Guid>> CreateAsync(
        CreateServiceHistoryRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<ServiceHistoryDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<ServiceHistoryDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        UpdateServiceHistoryRequest request,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
