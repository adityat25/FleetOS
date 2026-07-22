using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Trips.Interfaces;

public interface ITripExpenseService
{
    Task<Result<TripExpenseDto>>
        CreateAsync(
            CreateTripExpenseRequest request,
            CancellationToken cancellationToken);

    Task<Result<PagedResult<TripExpenseDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<TripExpenseDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result<List<TripExpenseDto>>>
        GetByTripIdAsync(
            Guid tripId,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdateTripExpenseRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}
