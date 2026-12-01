using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IDriverAssignmentService
{
    Task<Result<Guid>> CreateAsync(
        CreateDriverAssignmentRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<DriverAssignmentDto>>>
    GetAllAsync(
        PagedRequest request,
        CancellationToken cancellationToken);

    Task<Result<DriverAssignmentDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        UpdateDriverAssignmentRequest request,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
