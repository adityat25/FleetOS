using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Infrastructure.Services.Trucks;

public class TruckDocumentService
    : ITruckDocumentService
{
    private readonly IRepository<Truck> _trucks;
    private readonly ITruckDocumentRepository _truckDocumentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public TruckDocumentService(
        IRepository<Truck> trucks,
        ITruckDocumentRepository truckDocumentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trucks = trucks;
        _truckDocumentRepository = truckDocumentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateTruckDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var truckExists =
            await _trucks.ExistsAsync(
                    x => x.Id == request.TruckId,
                    cancellationToken);

        if (!truckExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        var document =
            new TruckDocument(
                request.TruckId,
                request.DocumentType,
                request.DocumentNumber,
                request.IssueDate,
                request.ExpiryDate,
                request.DocumentFilePath);

        await _truckDocumentRepository.AddAsync(document, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _truckDocumentRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<TruckDocumentDto>>(
                page.Items);

        var result =
            new PagedResult<TruckDocumentDto>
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
            PagedResult<TruckDocumentDto>>
            .Ok(result);
    }

    public async Task<Result<TruckDocumentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var document =
            await _truckDocumentRepository.GetDetailsAsync(id, cancellationToken);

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
            await _truckDocumentRepository.GetByIdAsync(id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.TruckDocument));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document =
            await _truckDocumentRepository.GetByIdAsync(id, cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.TruckDocument));
        }

        document.MarkAsDeleted();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.TruckDocument));
    }
}