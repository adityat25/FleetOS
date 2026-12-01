using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IEMIInstallmentService
{
    Task<Result<Guid>> CreateAsync(
        CreateEMIInstallmentRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<EMIInstallmentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<EMIInstallmentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result> MarkAsPaidAsync(
        Guid id,
        UpdateEMIInstallmentRequest request,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
