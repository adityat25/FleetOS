using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using FleetOS.Domain.Factories.Billings;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

public sealed class PaymentAllocationService
    : IPaymentAllocationService
{
    private readonly FleetDbContext
        _context;

    private readonly IMapper
        _mapper;

    public PaymentAllocationService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreatePaymentAllocationRequest request,
            CancellationToken cancellationToken)
    {
        var payment =
            await _context.Payments
                .Include(
                    x => x.Allocations)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id ==
                        request.PaymentId,
                    cancellationToken);

        if (payment is null)
        {
            return Result<Guid>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Payment));
        }

        var invoice =
            await _context.Invoices
                .Include(
                    x => x.PaymentAllocations)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id ==
                        request.InvoiceId,
                    cancellationToken);

        if (invoice is null)
        {
            return Result<Guid>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Invoice));
        }

        if (payment.CustomerId !=
            invoice.CustomerId)
        {
            return Result<Guid>
                .Failure(
                    "Payment and invoice belong to different customers.");
        }

        if (invoice.Status ==
            InvoiceStatusEnum.Cancelled)
        {
            return Result<Guid>
                .Failure(
                    "Cancelled invoice cannot receive payments.");
        }

        if (request.AllocatedAmount <=
            0)
        {
            return Result<Guid>
                .Failure(
                    "Allocated amount must be greater than zero.");
        }

        if (payment
            .UnallocatedAmount <
            request.AllocatedAmount)
        {
            return Result<Guid>
                .Failure(
                    "Insufficient unallocated payment balance.");
        }

        if (invoice
            .OutstandingAmount <
            request.AllocatedAmount)
        {
            return Result<Guid>
                .Failure(
                    "Allocation amount exceeds invoice outstanding amount.");
        }

        var allocation =
            PaymentAllocationFactory
                .Create(
                    request.PaymentId,
                    request.InvoiceId,
                    request.AllocatedAmount,
                    request.Remarks);

        await _context
    .PaymentAllocations
    .AddAsync(
        allocation,
        cancellationToken);

        invoice.RecalculatePaymentStatus();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result<Guid>
            .Ok(
                allocation.Id,
                MessageHelper.Created(
                    EntityNames.PaymentAllocation));
    }

    public async Task<
        Result<
            PagedResult<
                PaymentAllocationDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context
                .PaymentAllocations
                .AsNoTracking()
                .Include(
                    x => x.Payment)
                .Include(
                    x => x.Invoice);

        var totalRecords =
            await query
                .CountAsync(
                    cancellationToken);

        var allocations =
            await query
                .OrderByDescending(
                    x => x.CreatedAt)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<
                    PaymentAllocationDto>>(
                allocations);

        var result =
            new PagedResult<
                PaymentAllocationDto>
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
                PaymentAllocationDto>>
            .Ok(
                result);
    }

    public async Task<
        Result<
            PaymentAllocationDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var allocation =
            await _context
                .PaymentAllocations
                .AsNoTracking()
                .Include(
                    x => x.Payment)
                .Include(
                    x => x.Invoice)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (allocation is null)
        {
            return Result<
                PaymentAllocationDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.PaymentAllocation));
        }

        var dto =
            _mapper.Map<
                PaymentAllocationDetailDto>(
                allocation);

        return Result<
            PaymentAllocationDetailDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdatePaymentAllocationRequest request,
            CancellationToken cancellationToken)
    {
        return Result.Failure(
            "Payment allocations cannot be modified. Delete and recreate instead.");
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var allocation =
            await _context
                .PaymentAllocations
                .Include(
                    x => x.Invoice)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (allocation is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.PaymentAllocation));
        }

        allocation
    .SoftDelete();

        allocation
            .Invoice
            .RecalculatePaymentStatus();

        await _context
            .SaveChangesAsync(
                cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.PaymentAllocation));
    }
}