using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

public sealed class VehicleService(IVehicleRepository vehicles, IUnitOfWork unitOfWork, IMapper mapper) : IVehicleService
{
    public async Task<Result<Guid>> CreateAsync(CreateVehicleRequest request, bool legacy, CancellationToken cancellationToken)
    {
        var details = GetDetails(request);
        if (legacy && !IsLegacyType(details.VehicleType))
            return Result<Guid>.Failure("This route accepts legacy fleet vehicle types only.");
        if (await vehicles.HasDuplicateIdentifiersAsync(details, null, cancellationToken))
            return Result<Guid>.Failure("A vehicle already uses one of these identifiers.");

        try
        {
            var vehicle = new Vehicle(details);
            await vehicles.AddAsync(vehicle, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Ok(vehicle.Id, "Vehicle created.");
        }
        catch (ArgumentException error)
        {
            return Result<Guid>.Failure(error.Message);
        }
        catch (DbUpdateException error) when (IsDuplicate(error))
        {
            return Result<Guid>.Failure("A vehicle already uses one of these identifiers.");
        }
    }

    public async Task<Result<PagedResult<VehicleDto>>> GetAllAsync(
        VehicleQuery request, bool legacy, CancellationToken cancellationToken)
    {
        var page = await vehicles.GetPageAsync(request, legacy, cancellationToken);
        return Result<PagedResult<VehicleDto>>.Ok(new()
        {
            Items = mapper.Map<List<VehicleDto>>(page.Items),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        });
    }

    public async Task<Result<VehicleDetailDto>> GetByIdAsync(Guid id, bool legacy, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetReadOnlyByIdAsync(id, cancellationToken);
        return IsVisible(vehicle, legacy)
            ? Result<VehicleDetailDto>.Ok(mapper.Map<VehicleDetailDto>(vehicle))
            : Result<VehicleDetailDto>.Failure("Vehicle not found.");
    }

    public async Task<Result> UpdateAsync(
        Guid id, UpdateVehicleRequest request, bool legacy, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetByIdAsync(id, cancellationToken);
        if (vehicle is null || !IsVisible(vehicle, legacy))
            return Result.Failure("Vehicle not found.");

        var details = GetDetails(request, vehicle.VehicleType, legacy);
        if (legacy && !IsLegacyType(details.VehicleType))
            return Result.Failure("This route accepts legacy fleet vehicle types only.");
        if (details.VehicleType != vehicle.VehicleType &&
            (vehicle.VehicleStatus == VehicleStatusEnum.OnTrip || await vehicles.HasOpenTripAsync(id, cancellationToken)))
            return Result.Failure("Finish or cancel the vehicle's trips before changing its type.");
        if (await vehicles.HasDuplicateIdentifiersAsync(details, id, cancellationToken))
            return Result.Failure("A vehicle already uses one of these identifiers.");

        try
        {
            vehicle.Update(details);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("Vehicle updated.");
        }
        catch (ArgumentException error)
        {
            return Result.Failure(error.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The vehicle changed. Reload it and try again.");
        }
        catch (DbUpdateException error) when (IsDuplicate(error))
        {
            return Result.Failure("A vehicle already uses one of these identifiers.");
        }
    }

    public async Task<Result> DeleteAsync(Guid id, bool legacy, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetByIdAsync(id, cancellationToken);
        if (vehicle is null || !IsVisible(vehicle, legacy))
            return Result.Failure("Vehicle not found.");
        if (vehicle.VehicleStatus == VehicleStatusEnum.OnTrip || await vehicles.HasOpenTripAsync(id, cancellationToken))
            return Result.Failure("Finish or cancel the vehicle's trips before deleting it.");

        vehicle.SoftDelete();
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("Vehicle deleted.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The vehicle changed. Reload it and try again.");
        }
    }

    private static VehicleDetails GetDetails(
        VehicleRequestBase request, VehicleTypeEnum? currentType = null, bool legacy = false)
    {
        VehicleTypeEnum? categoryType = request.VehicleCategory switch
        {
            VehicleCategoryEnum.Trailer => VehicleTypeEnum.Trailer,
            VehicleCategoryEnum.Container => VehicleTypeEnum.Container,
            null => null,
            _ => VehicleTypeEnum.Truck
        };
        var type = request.VehicleType ?? (legacy ? categoryType ?? currentType : currentType ?? categoryType)
            ?? VehicleTypeEnum.Truck;
        var category = type switch
        {
            VehicleTypeEnum.Trailer => VehicleCategoryEnum.Trailer,
            VehicleTypeEnum.Container => VehicleCategoryEnum.Container,
            VehicleTypeEnum.Truck when request.VehicleCategory is not (VehicleCategoryEnum.Trailer or VehicleCategoryEnum.Container)
                => request.VehicleCategory,
            _ => null
        };
        var towable = type is VehicleTypeEnum.Trailer or VehicleTypeEnum.Container;
        // Older clients submitted identifiers and fuel data even for trailers and containers.
        // Retain those stored values on edits so legacy records can be round-tripped.
        return new VehicleDetails(
            type, request.OwnershipType, request.VehicleNumber.Trim(),
            Normalize(request.RegistrationNumber), Normalize(request.ChassisNumber), Normalize(request.EngineNumber),
            request.Manufacturer.Trim(), request.Model.Trim(), request.ManufacturingYear, request.FuelType,
            category, request.CapacityTon, towable ? null : request.SeatCapacity, request.PurchaseDate, request.PurchasePrice);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool IsVisible(Vehicle? vehicle, bool legacy) => vehicle is not null && (!legacy || IsLegacyType(vehicle.VehicleType));
    private static bool IsLegacyType(VehicleTypeEnum type) => type is VehicleTypeEnum.Truck or VehicleTypeEnum.Trailer or VehicleTypeEnum.Container;
    private static bool IsDuplicate(DbUpdateException error) => error.InnerException is SqlException { Number: 2601 or 2627 };
}
