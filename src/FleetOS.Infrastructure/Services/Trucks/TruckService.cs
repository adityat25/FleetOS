using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Infrastructure.Services;

public class TruckService : ITruckService
{
    private readonly IRepository<Truck> _trucks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public TruckService(
        IRepository<Truck> trucks,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _trucks = trucks;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateTruckRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _trucks.ExistsAsync(
                    x => x.RegistrationNumber ==
                         request.RegistrationNumber,
                    cancellationToken);

        if (exists)
        {
            return Result<Guid>.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.TruckRegistrationNumber));
        }

        var truck =
            new Truck(
                request.OwnershipType,
                request.TruckNumber,
                request.RegistrationNumber,
                request.ChassisNumber,
                request.EngineNumber,
                request.Manufacturer,
                request.Model,
                request.ManufacturingYear,
                request.FuelType,
                request.TruckCategory,
                request.CapacityTon,
                request.PurchaseDate,
                request.PurchasePrice);

        await _trucks.AddAsync(truck, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            truck.Id,
            MessageHelper.Created(
                EntityNames.Truck));
    }

    public async Task<Result<PagedResult<TruckDto>>> GetAllAsync(
    PagedRequest request,
    CancellationToken cancellationToken)
    {
        var page = await _trucks.GetPageAsync(request, x => x.TruckNumber, cancellationToken);

        var items =
            _mapper.Map<List<TruckDto>>(page.Items);

        var result =
            new PagedResult<TruckDto>
            {
                Items = items,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalRecords = page.TotalRecords
            };

        return Result<PagedResult<TruckDto>>
            .Ok(result);
    }

    public async Task<Result<TruckDetailDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var truck =
            await _trucks.GetReadOnlyByIdAsync(id, cancellationToken);

        if (truck is null)
        {
            return Result<TruckDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Truck));
        }

        var dto =
            _mapper.Map<TruckDetailDto>(truck);

        return Result<TruckDetailDto>
            .Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateTruckRequest request,
        CancellationToken cancellationToken)
    {
        var truck =
            await _trucks.GetByIdAsync(id, cancellationToken);

        if (truck is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        var duplicate =
            await _trucks.ExistsAsync(
                    x =>
                        x.Id != id &&
                        x.RegistrationNumber ==
                        request.RegistrationNumber,
                    cancellationToken);

        if (duplicate)
        {
            return Result.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.TruckRegistrationNumber));
        }

        truck.Update(
            request.OwnershipType,
            request.TruckNumber,
            request.RegistrationNumber,
            request.ChassisNumber,
            request.EngineNumber,
            request.Manufacturer,
            request.Model,
            request.ManufacturingYear,
            request.FuelType,
            request.TruckCategory,
            request.CapacityTon,
            request.PurchaseDate,
            request.PurchasePrice);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Truck));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var truck =
            await _trucks.GetByIdAsync(id, cancellationToken);

        if (truck is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Truck));
        }

        truck.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Truck));
    }
}