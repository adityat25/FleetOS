using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Infrastructure.Services.Trucks;

public class EMIInstallmentService
    : IEMIInstallmentService
{
    private readonly IRepository<TruckLoan> _truckLoans;
    private readonly IEMIInstallmentRepository _eMIInstallmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public EMIInstallmentService(
        IRepository<TruckLoan> truckLoans,
        IEMIInstallmentRepository eMIInstallmentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _truckLoans = truckLoans;
        _eMIInstallmentRepository = eMIInstallmentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateEMIInstallmentRequest request,
        CancellationToken cancellationToken)
    {
        var loan =
            await _truckLoans.GetByIdAsync(request.TruckLoanId, cancellationToken);

        if (loan is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckLoan));
        }

        var alreadyExists =
            await _eMIInstallmentRepository.ExistsAsync(
                    x =>
                        x.TruckLoanId ==
                        request.TruckLoanId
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
                request.TruckLoanId,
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