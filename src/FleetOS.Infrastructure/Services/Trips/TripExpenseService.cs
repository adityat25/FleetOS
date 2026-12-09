using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Infrastructure.Services.Trips;

public sealed class TripExpenseService
    : ITripExpenseService
{
    private readonly IRepository<Trip> _trips;
    private readonly ITripExpenseRepository _tripExpenseRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public TripExpenseService(
        IRepository<Trip> trips,
        ITripExpenseRepository tripExpenseRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trips = trips;
        _tripExpenseRepository = tripExpenseRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<
        Result<TripExpenseDto>>
        CreateAsync(
            CreateTripExpenseRequest request,
            CancellationToken cancellationToken)
    {
        if (request.ExpenseType == TripExpenseTypeEnum.CrewPay)
            return Result<TripExpenseDto>.Failure("Crew pay is recorded when a trip is completed.");

        var trip =
            await _trips.GetByIdAsync(request.TripId, cancellationToken);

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
            new TripExpense(
                request.TripId,
                request.ExpenseType,
                request.ExpenseDate,
                request.Amount,
                request.Description,
                request.ReceiptNumber);

        await _tripExpenseRepository.AddAsync(expense, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        expense =
            await _tripExpenseRepository.GetRequiredWithTripAsync(expense.Id, cancellationToken);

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
        var page = await _tripExpenseRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<TripExpenseDto>>(
                    page.Items);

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
                        page.TotalRecords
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
            await _tripExpenseRepository.ListByTripAsync(tripId, cancellationToken);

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
            await _tripExpenseRepository.GetWithTripAsync(id, cancellationToken);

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
            await _tripExpenseRepository.GetByIdAsync(id, cancellationToken);

        if (expense is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TripExpense));
        }

        if (expense.ExpenseType == TripExpenseTypeEnum.CrewPay || request.ExpenseType == TripExpenseTypeEnum.CrewPay)
            return Result.Failure("Crew pay entries come from the trip's recorded crew.");

        expense.Update(
            request.ExpenseType,
            request.ExpenseDate,
            request.Amount,
            request.Description,
            request.ReceiptNumber);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _tripExpenseRepository.GetByIdAsync(id, cancellationToken);

        if (expense is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TripExpense));
        }

        if (expense.ExpenseType == TripExpenseTypeEnum.CrewPay)
            return Result.Failure("Crew pay entries come from the trip's recorded crew.");

        expense.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TripExpense));
    }
}