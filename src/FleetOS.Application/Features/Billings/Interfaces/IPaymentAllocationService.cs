using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Billings.Interfaces;

public interface IPaymentAllocationService
{
    Task<Result<Guid>>
        CreateAsync(
            CreatePaymentAllocationRequest request,
            CancellationToken cancellationToken);

    Task<Result<
        PagedResult<
            PaymentAllocationDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<
        PaymentAllocationDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdatePaymentAllocationRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}
