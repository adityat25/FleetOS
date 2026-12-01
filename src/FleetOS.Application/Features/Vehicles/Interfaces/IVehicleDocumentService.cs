using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IVehicleDocumentService
{
    Task<Result<Guid>> CreateAsync(
        CreateVehicleDocumentRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<VehicleDocumentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<VehicleDocumentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        UpdateVehicleDocumentRequest request,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
