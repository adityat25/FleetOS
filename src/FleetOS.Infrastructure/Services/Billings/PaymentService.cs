using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Customers;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

public sealed class PaymentService
    : IPaymentService
{
    private readonly IRepository<Customer> _customers;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IUnitOfWork _unitOfWork;

    private readonly IMapper _mapper;

    public PaymentService(
        IRepository<Customer> customers,
        IPaymentRepository paymentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _customers = customers;
        _paymentRepository = paymentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreatePaymentRequest request,
            CancellationToken cancellationToken)
    {
        var customer =
            await _customers.GetByIdAsync(request.CustomerId, cancellationToken);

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
            new Payment(
                request.CustomerId,
                paymentNumber,
                request.PaymentDate,
                request.TotalAmount,
                request.PaymentMode,
                request.ReferenceNumber,
                request.Remarks);

        await _paymentRepository.AddAsync(payment, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _paymentRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<PaymentDto>>(
                page.Items);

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
                    page.TotalRecords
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
            await _paymentRepository.GetDetailsAsync(id, cancellationToken);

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
            await _paymentRepository.GetWithAllocationsAsync(id, cancellationToken);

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

        return await SaveAsync(MessageHelper.Updated(EntityNames.Payment), cancellationToken);
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var payment =
            await _paymentRepository.GetWithAllocationsAsync(id, cancellationToken);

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

        return await SaveAsync(MessageHelper.Deleted(EntityNames.Payment), cancellationToken);
    }

    private async Task<Result> SaveAsync(string message, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok(message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The payment changed. Reload and try again.");
        }
    }
}
