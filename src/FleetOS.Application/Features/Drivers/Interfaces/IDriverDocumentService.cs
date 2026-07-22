using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Drivers.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Drivers.Interfaces;

public interface IDriverDocumentService
{
    Task<Result<Guid>> CreateAsync(
        CreateDriverDocumentRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<DriverDocumentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<DriverDocumentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
            Guid id,
            UpdateDriverDocumentRequest request,
            CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}
