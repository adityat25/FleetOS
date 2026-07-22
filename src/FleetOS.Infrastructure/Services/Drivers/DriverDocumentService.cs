using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Drivers.DTOs;
using FleetOS.Application.Features.Drivers.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories.Drivers;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Drivers;

public class DriverDocumentService
    : IDriverDocumentService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public DriverDocumentService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateDriverDocumentRequest request,
            CancellationToken cancellationToken)
    {
        var driverExists =
            await _context.Drivers
                .AnyAsync(
                    x =>
                        x.Id ==
                        request.DriverId,
                    cancellationToken);

        if (!driverExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        var document =
            DriverDocumentFactory.Create(
                request.DriverId,
                request.DocumentType,
                request.DocumentNumber,
                request.IssueDate,
                request.ExpiryDate,
                request.DocumentFilePath);

        await _context.DriverDocuments
            .AddAsync(
                document,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result<Guid>.Ok(
            document.Id,
            MessageHelper.Created(
                EntityNames.DriverDocument));
    }

    public async Task<
        Result<PagedResult<DriverDocumentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context.DriverDocuments
                .Include(x => x.Driver)
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var documents =
            await query
                .OrderBy(
                    x => x.ExpiryDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<DriverDocumentDto>>(
                documents);

        var result =
            new PagedResult<
                DriverDocumentDto>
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
                DriverDocumentDto>>
            .Ok(result);
    }

    public async Task<
        Result<DriverDocumentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var document =
            await _context.DriverDocuments
                .Include(
                    x => x.Driver)
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (document is null)
        {
            return Result<
                DriverDocumentDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.DriverDocument));
        }

        var dto =
            _mapper.Map<
                DriverDocumentDto>(
                document);

        return Result<
            DriverDocumentDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateDriverDocumentRequest request,
            CancellationToken cancellationToken)
    {
        var document =
            await _context.DriverDocuments
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.DriverDocument));
        }

        document.Update(
            request.DocumentNumber,
            request.IssueDate,
            request.ExpiryDate,
            request.DocumentFilePath);

        document.ChangeCurrentStatus(
            request.IsCurrent);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.DriverDocument));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var document =
            await _context.DriverDocuments
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.DriverDocument));
        }

        document.MarkAsDeleted();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.DriverDocument));
    }
}