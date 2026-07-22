using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Models;


namespace FleetOS.Application.Features.Trucks.Interfaces
{
    public interface ITruckLoanService
    {
        Task<Result<Guid>> CreateAsync(
            CreateTruckLoanRequest request,
            CancellationToken cancellationToken);

        Task<Result<PagedResult<TruckLoanDto>>>
            GetAllAsync(
                PagedRequest request,
                CancellationToken cancellationToken);

        Task<Result<TruckLoanDto>>
            GetByIdAsync(
                Guid id,
                CancellationToken cancellationToken);

        Task<Result> UpdateAsync(
            Guid id,
            UpdateTruckLoanRequest request,
            CancellationToken cancellationToken);

        Task<Result> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken);

        Task<Result> ChangeStatusAsync(
            Guid id,
            ChangeTruckLoanStatusRequest request,
            CancellationToken cancellationToken);
    }
}
