using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.VehicleOdometers.DTOs;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IVehicleOdometerService
{
    Task<Result<Guid>>CreateAsync(CreateVehicleOdometerRequest request,CancellationToken cancellationToken);

    Task<Result>UpdateAsync(Guid id,UpdateVehicleOdometerRequest request,CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid id,CancellationToken cancellationToken = default);

    Task<Result<VehicleOdometerDetailDto>> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);

    Task<Result<PagedResult<VehicleOdometerDto>>> GetAllAsync(VehicleOdometerQuery filter, CancellationToken cancellationToken = default);
}
