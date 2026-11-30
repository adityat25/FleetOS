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

public class TruckLoanService : ITruckLoanService
{
    private readonly IRepository<Truck> _trucks;
    private readonly ITruckLoanRepository _truckLoanRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public TruckLoanService(
        IRepository<Truck> trucks,
        ITruckLoanRepository truckLoanRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trucks = trucks;
        _truckLoanRepository = truckLoanRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateTruckLoanRequest request,
        CancellationToken cancellationToken)
    {
        var truckExists =
            await _trucks.ExistsAsync(
                    x => x.Id == request.TruckId,
                    cancellationToken);

        if (!truckExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        var loan =
            new TruckLoan(
                request.TruckId,
                request.LoanProvider,
                request.LoanAmount,
                request.InterestRate,
                request.TenureMonths,
                request.EMIAmount,
                request.LoanStartDate,
                request.LoanEndDate);

        await _truckLoanRepository.AddAsync(loan, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            loan.Id,
            MessageHelper.Created(
                EntityNames.TruckLoan));
    }

    public async Task<Result<PagedResult<TruckLoanDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _truckLoanRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<List<TruckLoanDto>>(
                page.Items);

        return Result<PagedResult<TruckLoanDto>>
            .Ok(
                new PagedResult<TruckLoanDto>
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

    public async Task<Result<TruckLoanDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var loan =
            await _truckLoanRepository.GetDetailsAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result<TruckLoanDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TruckLoan));
        }

        return Result<TruckLoanDto>.Ok(
            _mapper.Map<TruckLoanDto>(
                loan));
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateTruckLoanRequest request,
        CancellationToken cancellationToken)
    {
        var loan =
            await _truckLoanRepository.GetByIdAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckLoan));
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
                EntityNames.TruckLoan));
    }

    public async Task<Result> ChangeStatusAsync(
        Guid id,
        ChangeTruckLoanStatusRequest request,
        CancellationToken cancellationToken)
    {
        var loan =
            await _truckLoanRepository.GetByIdAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckLoan));
        }

        loan.ChangeStatus(
            request.Status);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.TruckLoan));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var loan =
            await _truckLoanRepository.GetByIdAsync(id, cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckLoan));
        }

        loan.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckLoan));
    }
}
