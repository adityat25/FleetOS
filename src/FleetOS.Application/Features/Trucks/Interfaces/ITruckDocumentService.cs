using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Trucks.Interfaces;

public interface ITruckDocumentService
{
    Task<Result<Guid>> CreateAsync(
        CreateTruckDocumentRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<TruckDocumentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<TruckDocumentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        UpdateTruckDocumentRequest request,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
