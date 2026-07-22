using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

public sealed class PaymentService
    : IPaymentService
{
    private readonly FleetDbContext _context;

    private readonly IMapper _mapper;

    public PaymentService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreatePaymentRequest request,
            CancellationToken cancellationToken)
    {
        var customer =
            await _context.Customers
                .FirstOrDefaultAsync(
                    x =>
                        x.Id ==
                        request.CustomerId,
                    cancellationToken);

        if (customer is null)
        {
            return Result<Guid>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Customer));
        }

        var paymentNumber =
            $"PAY-{DateTime.UtcNow:yyyyMMddHHmmss}";

        var payment =
            PaymentFactory.Create(
                request.CustomerId,
                paymentNumber,
                request.PaymentDate,
                request.TotalAmount,
                request.PaymentMode,
                request.ReferenceNumber,
                request.Remarks);

        await _context.Payments
            .AddAsync(
                payment,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result<Guid>.Ok(
            payment.Id,
            MessageHelper.Created(
                EntityNames.Payment));
    }

    public async Task<
        Result<PagedResult<PaymentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context.Payments
                .AsNoTracking()
                .Include(
                    x => x.Customer);

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var payments =
            await query
                .OrderByDescending(
                    x => x.PaymentDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<PaymentDto>>(
                payments);

        var result =
            new PagedResult<
                PaymentDto>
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
                PaymentDto>>
            .Ok(result);
    }

    public async Task<
        Result<PaymentDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var payment =
            await _context.Payments
                .AsNoTracking()
                .Include(
                    x => x.Customer)
                .Include(
                    x => x.Allocations)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (payment is null)
        {
            return Result<
                PaymentDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Payment));
        }

        var dto =
            _mapper.Map<
                PaymentDetailDto>(
                payment);

        return Result<
            PaymentDetailDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdatePaymentRequest request,
            CancellationToken cancellationToken)
    {
        var payment =
            await _context.Payments
                .Include(
                    x => x.Allocations)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (payment is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Payment));
        }

        if (payment
            .Allocations
            .Any())
        {
            return Result
                .Failure(
                    "Allocated payment cannot be modified.");
        }

        payment.Update(
            request.PaymentDate,
            request.PaymentMode,
            request.ReferenceNumber,
            request.Remarks);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Payment));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var payment =
            await _context.Payments
                .Include(
                    x => x.Allocations)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (payment is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Payment));
        }

        if (payment
            .Allocations
            .Any())
        {
            return Result
                .Failure(
                    "Allocated payment cannot be deleted.");
        }

        payment.SoftDelete();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Payment));
    }
}