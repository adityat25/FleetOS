using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Infrastructure.Services.Vehicles;

public class VehicleLoanService : IVehicleLoanService
{
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IVehicleLoanRepository _vehicleLoanRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public VehicleLoanService(
        IRepository<Vehicle> vehicles,
        IVehicleLoanRepository vehicleLoanRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _vehicles = vehicles;
        _vehicleLoanRepository = vehicleLoanRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateVehicleLoanRequest request,
        CancellationToken cancellationToken)
    {
        var vehicleExists =
            await _vehicles.ExistsAsync(
                    x => x.Id == request.VehicleId,
                    cancellationToken);

        if (!vehicleExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Vehicle));
        }

        var loan =
            new VehicleLoan(
                request.VehicleId,
                request.LoanProvider,
                request.LoanAmount,
                request.InterestRate,
                request.TenureMonths,
                request.EMIAmount,
                request.LoanStartDate,
                request.LoanEndDate);

        await _vehicleLoanRepository.AddAsync(loan, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            loan.Id,
            MessageHelper.Created(
                EntityNames.VehicleLoan));
    }

    public async Task<Result<PagedResult<VehicleLoanDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _vehicleLoanRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<List<VehicleLoanDto>>(
                page.Items);

        return Result<PagedResult<VehicleLoanDto>>
            .Ok(
                new PagedResult<VehicleLoanDto>
                {
                    Items = items,
                    PageNumber =
                        request.PageNumber,
                    PageSize =
                        request.PageSize,
                    TotalRecords =
                        page.TotalRecords
                });
    }

    public async Task<Result<VehicleLoanDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var loan =
            await _vehicleLoanRepository.GetDetailsAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result<VehicleLoanDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.VehicleLoan));
        }

        return Result<VehicleLoanDto>.Ok(
            _mapper.Map<VehicleLoanDto>(
                loan));
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateVehicleLoanRequest request,
        CancellationToken cancellationToken)
    {
        var loan =
            await _vehicleLoanRepository.GetByIdAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleLoan));
        }

        loan.Update(
            request.LoanProvider,
            request.LoanAmount,
            request.InterestRate,
            request.TenureMonths,
            request.EMIAmount,
            request.LoanStartDate,
            request.LoanEndDate);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.VehicleLoan));
    }

    public async Task<Result> ChangeStatusAsync(
        Guid id,
        ChangeVehicleLoanStatusRequest request,
        CancellationToken cancellationToken)
    {
        var loan =
            await _vehicleLoanRepository.GetByIdAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleLoan));
        }

        loan.ChangeStatus(
            request.Status);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.VehicleLoan));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var loan =
            await _vehicleLoanRepository.GetByIdAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleLoan));
        }

        loan.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.VehicleLoan));
    }
}
