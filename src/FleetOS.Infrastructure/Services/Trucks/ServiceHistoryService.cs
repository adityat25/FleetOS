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

public class ServiceHistoryService
    : IServiceHistoryService
{
    private readonly IRepository<Truck> _trucks;
    private readonly IRepository<TruckOdometerHistory> _truckOdometerHistories;
    private readonly IServiceHistoryRepository _serviceHistoryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ServiceHistoryService(
        IRepository<Truck> trucks,
        IRepository<TruckOdometerHistory> truckOdometerHistories,
        IServiceHistoryRepository serviceHistoryRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trucks = trucks;
        _truckOdometerHistories = truckOdometerHistories;
        _serviceHistoryRepository = serviceHistoryRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateServiceHistoryRequest request,
        CancellationToken cancellationToken)
    {
        var truckExists =
            await _trucks.ExistsAsync(
                    x =>
                        x.Id ==
                        request.TruckId,
                    cancellationToken);

        if (!truckExists)
        {
            return Result<Guid>.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        if (request.TruckOdometerHistoryId
            .HasValue)
        {
            var odometerExists =
                await _truckOdometerHistories.ExistsAsync(
                        x =>
                            x.Id ==
                            request
                                .TruckOdometerHistoryId,
                        cancellationToken);

            if (!odometerExists)
            {
                return Result<Guid>
                    .Failure(
                        "Truck odometer history not found.");
            }
        }

        var service =
            new ServiceHistory(
                    request.TruckId,
                    request.TruckOdometerHistoryId,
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

        service.Update(
            request.TruckOdometerHistoryId,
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
}