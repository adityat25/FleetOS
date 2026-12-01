
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Customers.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Customers.Interfaces;

public interface ICustomerService
{
    Task<Result<Guid>> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<CustomerDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<CustomerDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
            Guid id,
            UpdateCustomerRequest request,
            CancellationToken cancellationToken);

    Task<Result> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}
