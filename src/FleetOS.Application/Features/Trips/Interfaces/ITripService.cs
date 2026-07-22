using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Trips.Interfaces;

public interface ITripService
{
    Task<Result<TripDto>>
    CreateAsync(
        CreateTripRequest request,
        CancellationToken cancellationToken);

    Task<Result<PagedResult<TripDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<TripDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdateTripRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result>
        StartTripAsync(
            Guid id,
            StartTripRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        CompleteTripAsync(
            Guid id,
            CompleteTripRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        AddAdvanceAsync(
            Guid id,
            AddAdvanceRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        CancelTripAsync(
            Guid id,
            CancelTripRequest request,
            CancellationToken cancellationToken);
}