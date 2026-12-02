using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

public sealed class PaymentAllocationService
    : IPaymentAllocationService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IPaymentAllocationRepository _paymentAllocationRepository;
    private readonly IUnitOfWork _unitOfWork;

    private readonly IMapper
        _mapper;

    public PaymentAllocationService(
        IPaymentRepository paymentRepository,
        IInvoiceRepository invoiceRepository,
        IPaymentAllocationRepository paymentAllocationRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _paymentRepository = paymentRepository;
        _invoiceRepository = invoiceRepository;
        _paymentAllocationRepository = paymentAllocationRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreatePaymentAllocationRequest request,
            CancellationToken cancellationToken)
    {
        var payment =
            await _paymentRepository.GetWithAllocationsAsync(request.PaymentId, cancellationToken);

        if (payment is null)
        {
            return Result<Guid>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Payment));
        }

        var invoice =
            await _invoiceRepository.GetWithAllocationsAsync(request.InvoiceId, cancellationToken);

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

        if (invoice.PaymentAllocations.Any(x => !x.IsDeleted && x.PaymentId == payment.Id))
            return Result<Guid>.Failure("This payment already has an active allocation to the invoice.");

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
            new PaymentAllocation(
                    request.PaymentId,
                    request.InvoiceId,
                    request.AllocatedAmount,
                    request.Remarks);

        await _paymentAllocationRepository.AddAsync(allocation, cancellationToken);

        invoice.RecalculatePaymentStatus();
        payment.SetUpdated();

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<Guid>.Failure("The payment or invoice changed. Reload and try again.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Result<Guid>.Failure("This payment already has an active allocation to the invoice.");
        }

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
        var page = await _paymentAllocationRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<
                    PaymentAllocationDto>>(
                page.Items);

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
                    page.TotalRecords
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
            await _paymentAllocationRepository.GetDetailsAsync(id, cancellationToken);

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
            await _paymentAllocationRepository.GetWithInvoiceAsync(id, cancellationToken);

        if (allocation is null)
        {
            return Result
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.PaymentAllocation));
        }

        allocation.SoftDelete();
        allocation.Invoice.RecalculatePaymentStatus();
        allocation.Payment.SetUpdated();

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The payment or invoice changed. Reload and try again.");
        }

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.PaymentAllocation));
    }
}
