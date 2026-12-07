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

public class ServiceHistoryService
    : IServiceHistoryService
{
    private readonly IRepository<Vehicle> _vehicles;
    private readonly IRepository<VehicleOdometerHistory> _vehicleOdometerHistories;
    private readonly IServiceHistoryRepository _serviceHistoryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ServiceHistoryService(
        IRepository<Vehicle> vehicles,
        IRepository<VehicleOdometerHistory> vehicleOdometerHistories,
        IServiceHistoryRepository serviceHistoryRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _vehicles = vehicles;
        _vehicleOdometerHistories = vehicleOdometerHistories;
        _serviceHistoryRepository = serviceHistoryRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateServiceHistoryRequest request,
        CancellationToken cancellationToken)
    {
        var vehicleExists =
            await _vehicles.ExistsAsync(
                    x =>
                        x.Id ==
                        request.VehicleId,
                    cancellationToken);

        if (!vehicleExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Vehicle));
        }

        if (!await HasValidOdometerAsync(request.VehicleOdometerHistoryId, request.VehicleId, cancellationToken))
            return Result<Guid>.Failure("Select an odometer record for this vehicle.");

        var service =
            new ServiceHistory(
                    request.VehicleId,
                    request.VehicleOdometerHistoryId,
                    request.ServiceDate,
                    request.ServiceType,
                    request.VendorName,
                    request.Description,
                    request.ServiceCost,
                    request.NextServiceDate,
                    request.NextServiceKm,
                    request.InvoiceNumber,
                    request.Remarks);

        await _serviceHistoryRepository.AddAsync(service, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            service.Id,
            MessageHelper.Created(
                EntityNames.ServiceHistory));
    }

    public async Task<
        Result<
            PagedResult<
                ServiceHistoryDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _serviceHistoryRepository.GetPageAsync(request, cancellationToken);

        var items =
            _mapper.Map<
                List<
                    ServiceHistoryDto>>(
                page.Items);

        var result =
            new PagedResult<
                ServiceHistoryDto>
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
                ServiceHistoryDto>>
            .Ok(result);
    }

    public async Task<
        Result<
            ServiceHistoryDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var service =
            await _serviceHistoryRepository.GetDetailsAsync(id, cancellationToken);

        if (service is null)
        {
            return Result<
                ServiceHistoryDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.ServiceHistory));
        }

        var dto =
            _mapper.Map<
                ServiceHistoryDto>(
                service);

        return Result<
            ServiceHistoryDto>
            .Ok(dto);
    }

    public async Task<Result>
        UpdateAsync(
            Guid id,
            UpdateServiceHistoryRequest request,
            CancellationToken cancellationToken)
    {
        var service =
            await _serviceHistoryRepository.GetByIdAsync(id, cancellationToken);

        if (service is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.ServiceHistory));
        }

        if (!await HasValidOdometerAsync(request.VehicleOdometerHistoryId, service.VehicleId, cancellationToken))
            return Result.Failure("Select an odometer record for this vehicle.");

        service.Update(
            request.VehicleOdometerHistoryId,
            request.ServiceDate,
            request.ServiceType,
            request.VendorName,
            request.Description,
            request.ServiceCost,
            request.NextServiceDate,
            request.NextServiceKm,
            request.InvoiceNumber,
            request.Remarks);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.ServiceHistory));
    }

    public async Task<Result>
        DeleteAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var service =
            await _serviceHistoryRepository.GetByIdAsync(id, cancellationToken);

        if (service is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.ServiceHistory));
        }

        service.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.ServiceHistory));
    }
    private Task<bool> HasValidOdometerAsync(Guid? odometerId, Guid vehicleId, CancellationToken cancellationToken) =>
        odometerId is { } id
            ? _vehicleOdometerHistories.ExistsAsync(
                reading => reading.Id == id && reading.VehicleId == vehicleId, cancellationToken)
            : Task.FromResult(true);
}