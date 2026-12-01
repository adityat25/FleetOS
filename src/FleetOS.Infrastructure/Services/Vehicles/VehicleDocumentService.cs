using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Infrastructure.Services.Vehicles;

public class VehicleDocumentService
    : IVehicleDocumentService
{
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IVehicleDocumentRepository _vehicleDocumentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public VehicleDocumentService(
        IRepository<Vehicle> vehicles,
        IVehicleDocumentRepository vehicleDocumentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _vehicles = vehicles;
        _vehicleDocumentRepository = vehicleDocumentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateVehicleDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var vehicleExists =
            await _vehicles.ExistsAsync(
                    x => x.Id == request.VehicleId,
                    cancellationToken);

        if (!vehicleExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Vehicle));
        }

        var document =
            new VehicleDocument(
                request.VehicleId,
                request.DocumentType,
                request.DocumentNumber,
                request.IssueDate,
                request.ExpiryDate,
                request.DocumentFilePath);

        await _vehicleDocumentRepository.AddAsync(document, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            document.Id,
            MessageHelper.Created(
                EntityNames.VehicleDocument));
    }

    public async Task<Result<PagedResult<VehicleDocumentDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _vehicleDocumentRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<VehicleDocumentDto>>(
                page.Items);

        var result =
            new PagedResult<VehicleDocumentDto>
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
            PagedResult<VehicleDocumentDto>>
            .Ok(result);
    }

    public async Task<Result<VehicleDocumentDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var document =
            await _vehicleDocumentRepository.GetDetailsAsync(id, cancellationToken);

        if (document is null)
        {
            return Result<
                VehicleDocumentDto>.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleDocument));
        }

        var dto =
            _mapper.Map<
                VehicleDocumentDto>(
                document);

        return Result<
            VehicleDocumentDto>.Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateVehicleDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var document =
            await _vehicleDocumentRepository.GetByIdAsync(id, cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleDocument));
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
                EntityNames.VehicleDocument));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document =
            await _vehicleDocumentRepository.GetByIdAsync(id, cancellationToken);

        if (document is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.VehicleDocument));
        }

        document.MarkAsDeleted();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.VehicleDocument));
    }
}