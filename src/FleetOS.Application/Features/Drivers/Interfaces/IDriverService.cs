using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Drivers.DTOs;
using FleetOS.Application.Models;

public interface IDriverService
{
    Task<Result<Guid>> CreateAsync(
        CreateDriverRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<DriverDto>>> GetAllAsync(
    PagedRequest request,
    CancellationToken cancellationToken);

    Task<Result<DriverDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        UpdateDriverRequest request,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}