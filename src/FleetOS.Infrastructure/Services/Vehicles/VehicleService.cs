using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

public sealed class VehicleService(IVehicleRepository vehicles, IUnitOfWork unitOfWork, IMapper mapper, FleetDbContext db) : IVehicleService
{
    public async Task<Result<Guid>> CreateAsync(CreateVehicleRequest request, CancellationToken cancellationToken)
    {
        if (TypeMismatch(request))
            return Result<Guid>.Failure("The vehicle type fields do not agree.");
        var details = GetDetails(request);
        if (!await db.VehicleTypes.AnyAsync(x => x.Id == (int)details.VehicleType && x.IsActive, cancellationToken))
            return Result<Guid>.Failure("Choose an active vehicle type.");
        if (await vehicles.HasDuplicateIdentifiersAsync(details, null, cancellationToken))
            return Result<Guid>.Failure("A vehicle already uses one of these identifiers.");

        try
        {
            var vehicle = new Vehicle(details);
            vehicle.ConfigureMaintenance(null, Normalize(request.EngineVariant), Normalize(request.OperatingProfile), "System");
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
        VehicleQuery request, CancellationToken cancellationToken)
    {
        var page = await vehicles.GetPageAsync(request, cancellationToken);
        return Result<PagedResult<VehicleDto>>.Ok(new()
        {
            Items = mapper.Map<List<VehicleDto>>(page.Items),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        });
    }

    public async Task<Result<VehicleDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetReadOnlyByIdAsync(id, cancellationToken);
        return vehicle is null
            ? Result<VehicleDetailDto>.Failure("Vehicle not found.")
            : Result<VehicleDetailDto>.Ok(mapper.Map<VehicleDetailDto>(vehicle));
    }

    public async Task<Result> UpdateAsync(
        Guid id, UpdateVehicleRequest request, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetByIdAsync(id, cancellationToken);
        if (vehicle is null)
            return Result.Failure("Vehicle not found.");

        if (TypeMismatch(request))
            return Result.Failure("The vehicle type fields do not agree.");
        var details = GetDetails(request, vehicle.VehicleType);
        if (details.VehicleType != vehicle.VehicleType &&
            !await db.VehicleTypes.AnyAsync(x => x.Id == (int)details.VehicleType && x.IsActive, cancellationToken))
            return Result.Failure("Choose an active vehicle type.");

        var variant = request.UpdateMaintenanceApplicability || request.EngineVariant is not null
            ? Normalize(request.EngineVariant) : vehicle.EngineVariant;
        var profile = request.UpdateMaintenanceApplicability || request.OperatingProfile is not null
            ? Normalize(request.OperatingProfile) : vehicle.OperatingProfile;
        if (vehicle.MaintenanceTemplateId is { } templateId)
        {
            var template = await db.VehicleMaintenanceTemplates.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == templateId, cancellationToken);
            if (template is null || !template.Matches((int)details.VehicleType, details.Manufacturer, details.Model,
                details.ManufacturingYear, variant, profile))
                return Result.Failure("Clear or change the assigned maintenance template before changing this vehicle's applicability.");
        }
        if (details.VehicleType != vehicle.VehicleType &&
            (vehicle.VehicleStatus == VehicleStatusEnum.OnTrip || await vehicles.HasOpenTripAsync(id, cancellationToken)))
            return Result.Failure("Finish or cancel the vehicle's trips before changing its type.");
        if (await vehicles.HasDuplicateIdentifiersAsync(details, id, cancellationToken))
            return Result.Failure("A vehicle already uses one of these identifiers.");

        try
        {
            vehicle.Update(details);
            if (variant != vehicle.EngineVariant || profile != vehicle.OperatingProfile)
                vehicle.ConfigureMaintenance(vehicle.MaintenanceTemplateId, variant, profile, "System");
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

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetByIdAsync(id, cancellationToken);
        if (vehicle is null)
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
        VehicleRequestBase request, VehicleTypeEnum? currentType = null)
    {
        var type = (VehicleTypeEnum?)request.VehicleTypeId ?? request.VehicleType ?? currentType ?? (request.VehicleCategory switch
        {
            VehicleCategoryEnum.Trailer => VehicleTypeEnum.Trailer,
            VehicleCategoryEnum.Container => VehicleTypeEnum.Container,
            _ => VehicleTypeEnum.Truck
        });
        var category = type switch
        {
            VehicleTypeEnum.Trailer => VehicleCategoryEnum.Trailer,
            VehicleTypeEnum.Container => VehicleCategoryEnum.Container,
            VehicleTypeEnum.Truck when request.VehicleCategory is not (VehicleCategoryEnum.Trailer or VehicleCategoryEnum.Container)
                => request.VehicleCategory,
            _ => null
        };
        var towable = type is VehicleTypeEnum.Trailer or VehicleTypeEnum.Container;
        // Preserve registration and fuel details when round-tripping existing towable records.
        return new VehicleDetails(
            type, request.OwnershipType, request.VehicleNumber.Trim(),
            Normalize(request.RegistrationNumber), Normalize(request.ChassisNumber), Normalize(request.EngineNumber),
            request.Manufacturer.Trim(), request.Model.Trim(), request.ManufacturingYear, request.FuelType,
            category, request.CapacityTon, towable ? null : request.SeatCapacity, request.PurchaseDate, request.PurchasePrice);
    }

    private static bool TypeMismatch(VehicleRequestBase request) =>
        request.VehicleTypeId.HasValue && request.VehicleType.HasValue && request.VehicleTypeId != (int)request.VehicleType;

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool IsDuplicate(DbUpdateException error) => error.InnerException is SqlException { Number: 2601 or 2627 };
}
