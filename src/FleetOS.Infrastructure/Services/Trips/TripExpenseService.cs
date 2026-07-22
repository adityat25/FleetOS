using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using FleetOS.Domain.Factories.Trips;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trips;

public sealed class TripExpenseService
    : ITripExpenseService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public TripExpenseService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<
        Result<TripExpenseDto>>
        CreateAsync(
            CreateTripExpenseRequest request,
            CancellationToken cancellationToken)
    {
        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    x =>
                        x.Id ==
                        request.TripId,
                    cancellationToken);

        if (trip is null)
        {
            return Result<
                TripExpenseDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Trip));
        }

        if (trip.TripStatus ==
            TripStatusEnum.Cancelled)
        {
            return Result<
                TripExpenseDto>
                .Failure(
                    "Cannot add expenses to cancelled trip.");
        }

        var expense =
            TripExpenseFactory.Create(
                request.TripId,
                request.ExpenseType,
                request.ExpenseDate,
                request.Amount,
                request.Description,
                request.ReceiptNumber);

        await _context.TripExpenses
            .AddAsync(
                expense,
                cancellationToken);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        expense =
            await _context
                .TripExpenses
                .Include(
                    x => x.Trip)
                .FirstAsync(
                    x =>
                        x.Id ==
                        expense.Id,
                    cancellationToken);

        return Result<
            TripExpenseDto>
            .Ok(
                _mapper.Map<
                    TripExpenseDto>(
                        expense),
                MessageHelper.Created(
                    EntityNames.TripExpense));
    }

    public async Task<
        Result<
            PagedResult<
                TripExpenseDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context.TripExpenses
                .AsNoTracking()
                .Include(
                    x => x.Trip);

        var totalRecords =
            await query
                .CountAsync(
                    cancellationToken);

        var expenses =
            await query
                .OrderByDescending(
                    x => x.ExpenseDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<TripExpenseDto>>(
                    expenses);

        return Result<
            PagedResult<
                TripExpenseDto>>
            .Ok(
                new PagedResult<
                    TripExpenseDto>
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

    public async Task<
        Result<
            List<
                TripExpenseDto>>>
        GetByTripIdAsync(
            Guid tripId,
            CancellationToken cancellationToken)
    {
        var expenses =
            await _context
                .TripExpenses
                .AsNoTracking()
                .Include(
                    x => x.Trip)
                .Where(
                    x =>
                        x.TripId ==
                        tripId)
                .OrderByDescending(
                    x => x.ExpenseDate)
                .ToListAsync(
                    cancellationToken);

        return Result<
            List<
                TripExpenseDto>>
            .Ok(
                _mapper.Map<
                    List<
                        TripExpenseDto>>(
                            expenses));
    }

    public async Task<
        Result<
            TripExpenseDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var expense =
            await _context
                .TripExpenses
                .Include(
                    x => x.Trip)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (expense is null)
        {
            return Result<
                TripExpenseDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.TripExpense));
        }

        return Result<
            TripExpenseDto>
            .Ok(
                _mapper.Map<
                    TripExpenseDto>(
                        expense));
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateTripExpenseRequest request,
            CancellationToken cancellationToken)
    {
        var expense =
            await _context
                .TripExpenses
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (expense is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TripExpense));
        }

        expense.Update(
            request.ExpenseType,
            request.ExpenseDate,
            request.Amount,
            request.Description,
            request.ReceiptNumber);

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.TripExpense));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var expense =
            await _context
                .TripExpenses
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (expense is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TripExpense));
        }

        expense.SoftDelete();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TripExpense));
    }
}