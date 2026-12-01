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

public class EMIInstallmentService
    : IEMIInstallmentService
{
    private readonly IRepository<VehicleLoan> _vehicleLoans;
    private readonly IEMIInstallmentRepository _eMIInstallmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public EMIInstallmentService(
        IRepository<VehicleLoan> vehicleLoans,
        IEMIInstallmentRepository eMIInstallmentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _vehicleLoans = vehicleLoans;
        _eMIInstallmentRepository = eMIInstallmentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateEMIInstallmentRequest request,
        CancellationToken cancellationToken)
    {
        var loan =
            await _vehicleLoans.GetByIdAsync(request.VehicleLoanId, cancellationToken);

        if (loan is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleLoan));
        }

        var alreadyExists =
            await _eMIInstallmentRepository.ExistsAsync(
                    x =>
                        x.VehicleLoanId ==
                        request.VehicleLoanId
                        &&
                        x.InstallmentNumber ==
                        request.InstallmentNumber,
                    cancellationToken);

        if (alreadyExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.EMIInstallment));
        }

        var installment =
            new EMIInstallment(
                request.VehicleLoanId,
                request.InstallmentNumber,
                request.DueDate,
                request.EMIAmount,
                "System");

        await _eMIInstallmentRepository.AddAsync(installment, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            installment.Id,
            MessageHelper.Created(
                EntityNames.EMIInstallment));
    }

    public async Task<
        Result<
            PagedResult<
                EMIInstallmentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _eMIInstallmentRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<EMIInstallmentDto>>(
                page.Items);

        var result =
            new PagedResult<
                EMIInstallmentDto>
            {
                Items = items,
                PageNumber =
                    request.PageNumber,
                PageSize =
                    request.PageSize,
                TotalRecords =
                    page.TotalRecords
            };

        return Result<
            PagedResult<
                EMIInstallmentDto>>
            .Ok(result);
    }

    public async Task<
        Result<
            EMIInstallmentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var installment =
            await _eMIInstallmentRepository.GetDetailsAsync(id, cancellationToken);

        if (installment is null)
        {
            return Result<
                EMIInstallmentDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.EMIInstallment));
        }

        var dto =
            _mapper.Map<
                EMIInstallmentDto>(
                installment);

        return Result<
            EMIInstallmentDto>
            .Ok(dto);
    }

    public async Task<Result>
        MarkAsPaidAsync(
            Guid id,
            UpdateEMIInstallmentRequest request,
            CancellationToken cancellationToken)
    {
        var installment =
            await _eMIInstallmentRepository.GetByIdAsync(id, cancellationToken);

        if (installment is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.EMIInstallment));
        }

        if (!request.PaidDate.HasValue)
        {
            return Result.Failure(
                "Paid date is required.");
        }

        installment.MarkAsPaid(
            request.PaidDate.Value,
            request.PaidAmount,
            request.PenaltyAmount,
            request.PaymentReferenceNo);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.EMIInstallment));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var installment =
            await _eMIInstallmentRepository.GetByIdAsync(id, cancellationToken);

        if (installment is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.EMIInstallment));
        }

        installment.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.EMIInstallment));
    }
}