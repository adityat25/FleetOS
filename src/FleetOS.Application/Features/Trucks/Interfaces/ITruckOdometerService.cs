using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.TruckOdometers.DTOs;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Trucks.Interfaces;

public interface ITruckOdometerService
{
    Task<Result<Guid>>CreateAsync(CreateTruckOdometerRequest request,CancellationToken cancellationToken);

    Task<Result>UpdateAsync(Guid id,UpdateTruckOdometerRequest request,CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid id,CancellationToken cancellationToken = default);

    Task<Result<TruckOdometerDetailDto>> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);

    Task<Result<PagedResult<TruckOdometerDto>>> GetAllAsync(PagedRequest filter, CancellationToken cancellationToken = default);
}
