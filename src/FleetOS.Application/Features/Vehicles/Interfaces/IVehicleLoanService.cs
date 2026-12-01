using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;


namespace FleetOS.Application.Features.Vehicles.Interfaces
{
    public interface IVehicleLoanService
    {
        Task<Result<Guid>> CreateAsync(
            CreateVehicleLoanRequest request,
            CancellationToken cancellationToken);

        Task<Result<PagedResult<VehicleLoanDto>>>
            GetAllAsync(
                PagedRequest request,
                CancellationToken cancellationToken);

        Task<Result<VehicleLoanDto>>
            GetByIdAsync(
                Guid id,
                CancellationToken cancellationToken);

        Task<Result> UpdateAsync(
            Guid id,
            UpdateVehicleLoanRequest request,
            CancellationToken cancellationToken);

        Task<Result> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);

        Task<Result> ChangeStatusAsync(
            Guid id,
            ChangeVehicleLoanStatusRequest request,
            CancellationToken cancellationToken);
    }
}
