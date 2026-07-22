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

public class TruckDocumentService
    : ITruckDocumentService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public TruckDocumentService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateTruckDocumentRequest request,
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

        var document =
            TruckDocumentFactory.Create(
                request.TruckId,
                request.DocumentType,
                request.DocumentNumber,
                request.IssueDate,
                request.ExpiryDate,
                request.DocumentFilePath);

        await _context.TruckDocuments
            .AddAsync(
                document,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result<Guid>.Ok(
            document.Id,
            MessageHelper.Created(
                EntityNames.TruckDocument));
    }

    public async Task<Result<PagedResult<TruckDocumentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var query =
            _context.TruckDocuments
                .Include(x => x.Truck)
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var documents =
            await query
                .OrderBy(x => x.ExpiryDate)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<TruckDocumentDto>>(
                documents);

        var result =
            new PagedResult<TruckDocumentDto>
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
            PagedResult<TruckDocumentDto>>
            .Ok(result);
    }

    public async Task<Result<TruckDocumentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var document =
            await _context.TruckDocuments
                .Include(x => x.Truck)
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (document is null)
        {
            return Result<
                TruckDocumentDto>.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckDocument));
        }

        var dto =
            _mapper.Map<
                TruckDocumentDto>(
                document);

        return Result<
            TruckDocumentDto>.Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateTruckDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var document =
            await _context.TruckDocuments
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckDocument));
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
                EntityNames.TruckDocument));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document =
            await _context.TruckDocuments
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckDocument));
        }

        document.MarkAsDeleted();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckDocument));
    }
}