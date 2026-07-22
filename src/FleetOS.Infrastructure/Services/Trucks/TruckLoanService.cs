using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories.Trucks;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trucks;

public class TruckLoanService : ITruckLoanService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public TruckLoanService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateTruckLoanRequest request,
        CancellationToken cancellationToken)
    {
        var truckExists =
            await _context.Trucks
                .AnyAsync(
                    x => x.Id == request.TruckId,
                    cancellationToken);

        if (!truckExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        var loan =
            TruckLoanFactory.Create(
                request.TruckId,
                request.LoanProvider,
                request.LoanAmount,
                request.InterestRate,
                request.TenureMonths,
                request.EMIAmount,
                request.LoanStartDate,
                request.LoanEndDate);

        await _context.TruckLoans.AddAsync(
            loan,
            cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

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
        var query =
            _context.TruckLoans
                .Include(x => x.Truck)
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var loans =
            await query
                .OrderByDescending(
                    x => x.LoanStartDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<List<TruckLoanDto>>(
                loans);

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
                        totalRecords
                });
    }

    public async Task<Result<TruckLoanDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var loan =
            await _context.TruckLoans
                .Include(x => x.Truck)
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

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
            await _context.TruckLoans
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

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

        await _context.SaveChangesAsync(
            cancellationToken);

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
            await _context.TruckLoans
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckLoan));
        }

        loan.ChangeStatus(
            request.Status);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.TruckLoan));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var loan =
            await _context.TruckLoans
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (loan is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckLoan));
        }

        loan.SoftDelete();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckLoan));
    }
}
