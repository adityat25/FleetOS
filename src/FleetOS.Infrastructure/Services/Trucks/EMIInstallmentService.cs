using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trucks;

public class EMIInstallmentService
    : IEMIInstallmentService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public EMIInstallmentService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateEMIInstallmentRequest request,
        CancellationToken cancellationToken)
    {
        var loan =
            await _context.TruckLoans
                .FirstOrDefaultAsync(
                    x => x.Id ==
                         request.TruckLoanId,
                    cancellationToken);

        if (loan is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckLoan));
        }

        var alreadyExists =
            await _context.EMIs
                .AnyAsync(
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

        await _context
            .EMIs
            .AddAsync(
                installment,
                cancellationToken);

        await _context
            .SaveChangesAsync(
                cancellationToken);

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
        var query =
            _context
                .EMIs
                .Include(
                    x => x.TruckLoan)
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var installments =
            await query
                .OrderBy(
                    x => x.DueDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<EMIInstallmentDto>>(
                installments);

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
                    totalRecords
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
            await _context
                .EMIs
                .Include(
                    x => x.TruckLoan)
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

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
            await _context
                .EMIs
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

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

        await _context
            .SaveChangesAsync(
                cancellationToken);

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
            await _context
                .EMIs
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (installment is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.EMIInstallment));
        }

        installment.SoftDelete();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.EMIInstallment));
    }
}