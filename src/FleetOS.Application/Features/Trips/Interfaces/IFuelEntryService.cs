using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Trips.Interfaces;

public interface IFuelEntryService
{
    Task<Result<FuelEntryDto>>
        CreateAsync(
            CreateFuelEntryRequest request,
            CancellationToken cancellationToken);

    Task<Result<PagedResult<FuelEntryDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken);

    Task<Result<FuelEntryDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);

    Task<Result<List<FuelEntryDto>>>
        GetByTripIdAsync(
            Guid tripId,
            CancellationToken cancellationToken);

    Task<Result>
        UpdateAsync(
            Guid id,
            UpdateFuelEntryRequest request,
            CancellationToken cancellationToken);

    Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);
}