using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Billing.Invoices.DTOs;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using FleetOS.Domain.Factories.Billings;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

public sealed class InvoiceService
    : IInvoiceService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public InvoiceService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateInvoiceRequest request,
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
            await _context.Invoices
                .AnyAsync(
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
            InvoiceFactory.Create(
                trip.Id,
                trip.CustomerId,
                invoiceNumber,
                request.InvoiceDate,
                request.DueDate,
                request.FreightAmount,
                request.GSTAmount,
                request.Remarks);

        await _context.Invoices
            .AddAsync(
                invoice,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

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
        var query =
            _context.Invoices
                .AsNoTracking()
                .Include(x => x.Customer)
                .Include(x => x.Trip);

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var invoices =
            await query
                .OrderByDescending(
                    x => x.InvoiceDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<InvoiceDto>>(
                invoices);

        var result =
            new PagedResult<InvoiceDto>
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
            await _context.Invoices
                .AsNoTracking()
                .Include(x => x.Customer)
                .Include(x => x.Trip)
                .Include(
                    x => x.PaymentAllocations)
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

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
            await _context.Invoices
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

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

        invoice.Update(
            request.DueDate,
            request.FreightAmount,
            request.GSTAmount,
            request.Remarks);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Invoice));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var invoice =
            await _context.Invoices
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == id,
                    cancellationToken);

        if (invoice is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Invoice));
        }

        if (invoice.Status !=
            InvoiceStatusEnum.Draft)
        {
            return Result.Failure(
                "Only draft invoices can be deleted.");
        }

        invoice.SoftDelete();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Invoice));
    }
}