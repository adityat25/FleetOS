using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IVehicleService
{
    Task<Result<Guid>> CreateAsync(CreateVehicleRequest request, bool legacy, CancellationToken cancellationToken);
    Task<Result<PagedResult<VehicleDto>>> GetAllAsync(VehicleQuery request, bool legacy, CancellationToken cancellationToken);
    Task<Result<VehicleDetailDto>> GetByIdAsync(Guid id, bool legacy, CancellationToken cancellationToken);
    Task<Result> UpdateAsync(Guid id, UpdateVehicleRequest request, bool legacy, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(Guid id, bool legacy, CancellationToken cancellationToken);
}
