using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Drivers.DTOs;
using FleetOS.Application.Features.Drivers.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;

namespace FleetOS.Infrastructure.Services.Drivers;

public class DriverDocumentService
    : IDriverDocumentService
{
    private readonly IRepository<Driver> _drivers;
    private readonly IDriverDocumentRepository _driverDocumentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public DriverDocumentService(
        IRepository<Driver> drivers,
        IDriverDocumentRepository driverDocumentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _drivers = drivers;
        _driverDocumentRepository = driverDocumentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>>
        CreateAsync(
            CreateDriverDocumentRequest request,
            CancellationToken cancellationToken)
    {
        var driverExists =
            await _drivers.ExistsAsync(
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
            new DriverDocument(
                request.DriverId,
                request.DocumentType,
                request.DocumentNumber,
                request.IssueDate,
                request.ExpiryDate,
                request.DocumentFilePath);

        await _driverDocumentRepository.AddAsync(document, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _driverDocumentRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<DriverDocumentDto>>(
                page.Items);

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
                    page.TotalRecords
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
            await _driverDocumentRepository.GetDetailsAsync(id, cancellationToken);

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
            await _driverDocumentRepository.GetByIdAsync(id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
            await _driverDocumentRepository.GetByIdAsync(id, cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.DriverDocument));
        }

        document.MarkAsDeleted();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.DriverDocument));
    }
}