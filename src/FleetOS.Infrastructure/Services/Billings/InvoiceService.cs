using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Billing.Invoices.DTOs;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

public sealed class InvoiceService
    : IInvoiceService
{
    private readonly IRepository<Trip> _trips;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public InvoiceService(
        IRepository<Trip> trips,
        IInvoiceRepository invoiceRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trips = trips;
        _invoiceRepository = invoiceRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateInvoiceRequest request,
            CancellationToken cancellationToken)
    {
        var trip =
            await _trips.GetByIdAsync(request.TripId, cancellationToken);

        if (trip is null)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Trip));
        }

        if (trip.TripStatus !=
            TripStatusEnum.Completed)
        {
            return Result<Guid>.Failure(
                "Invoice can only be created for completed trips.");
        }

        var exists =
            await _invoiceRepository.ExistsAsync(
                    x =>
                        x.TripId ==
                        request.TripId,
                    cancellationToken);

        if (exists)
        {
            return Result<Guid>.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.Invoice));
        }

        var invoiceNumber =
            $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}";

        var invoice =
            new Invoice(
                trip.Id,
                trip.CustomerId,
                invoiceNumber,
                request.InvoiceDate,
                request.DueDate,
                request.FreightAmount,
                request.GSTAmount,
                request.Remarks);

        await _invoiceRepository.AddAsync(invoice, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            invoice.Id,
            MessageHelper.Created(
                EntityNames.Invoice));
    }

    public async Task<
        Result<PagedResult<InvoiceDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _invoiceRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<InvoiceDto>>(
                page.Items);

        var result =
            new PagedResult<InvoiceDto>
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
            PagedResult<InvoiceDto>>
            .Ok(result);
    }

    public async Task<
        Result<InvoiceDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var invoice =
            await _invoiceRepository.GetDetailsAsync(id, cancellationToken);

        if (invoice is null)
        {
            return Result<
                InvoiceDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Invoice));
        }

        var dto =
            _mapper.Map<
                InvoiceDetailDto>(
                invoice);

        return Result<
            InvoiceDetailDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateInvoiceRequest request,
            CancellationToken cancellationToken)
    {
        var invoice =
            await _invoiceRepository.GetWithAllocationsAsync(id, cancellationToken);

        if (invoice is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Invoice));
        }

        if (invoice.Status ==
            InvoiceStatusEnum.Paid)
        {
            return Result.Failure(
                "Paid invoice cannot be modified.");
        }

        if (invoice.IssuedAt.HasValue && (request.FreightAmount != invoice.FreightAmount || request.GSTAmount != invoice.GSTAmount))
            return Result.Failure("Use an approved invoice adjustment to change an issued invoice's amount.");

        if (request.FreightAmount < 0 || request.GSTAmount < 0 ||
            (!invoice.IssuedAt.HasValue && request.FreightAmount + request.GSTAmount < invoice.PaidAmount))
            return Result.Failure("The invoice amounts must be nonnegative and cover the amount already paid.");

        invoice.Update(
            request.DueDate,
            request.FreightAmount,
            request.GSTAmount,
            request.Remarks);

        return await SaveAsync(MessageHelper.Updated(EntityNames.Invoice), cancellationToken);
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var invoice =
            await _invoiceRepository.GetWithAllocationsAsync(id, cancellationToken);

        if (invoice is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Invoice));
        }

        if (invoice.Status != InvoiceStatusEnum.Draft || invoice.PaidAmount > 0)
        {
            return Result.Failure(
                "Only draft invoices can be deleted.");
        }

        invoice.SoftDelete();

        return await SaveAsync(MessageHelper.Deleted(EntityNames.Invoice), cancellationToken);
    }

    public async Task<Result> IssueAsync(Guid id, string actor, CancellationToken cancellationToken)
    {
        var invoice = await _invoiceRepository.GetWithAllocationsAsync(id, cancellationToken);
        if (invoice is null || invoice.Status == InvoiceStatusEnum.Cancelled)
            return Result.Failure("Choose an active invoice to issue.");
        if (invoice.IssuedAt.HasValue)
            return Result.Ok("Invoice already issued.");
        invoice.Issue(actor);
        return await SaveAsync("Invoice issued.", cancellationToken);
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
            return Result.Failure("The invoice changed. Reload and try again.");
        }
    }
}
