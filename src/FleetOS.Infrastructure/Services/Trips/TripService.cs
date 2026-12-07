using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trips;

public sealed class TripService(
    IRepository<Customer> customers,
    IVehicleRepository vehicles,
    IRepository<Driver> drivers,
    IRepository<TripStatusHistory> history,
    IRepository<VehicleOdometerHistory> odometers,
    ITripRepository trips,
    IUnitOfWork unitOfWork,
    IMapper mapper) : ITripService
{
    public async Task<Result<TripDto>> CreateAsync(CreateTripRequest request, CancellationToken ct)
    {
        var validation = await ValidatePlanAsync(request, true, ct);
        if (!validation.Success)
            return Result<TripDto>.Failure(validation.Message);

        var selection = await SelectVehiclesAsync(request.VehicleId, request.AttachedVehicleIds ?? [], false, true, ct);
        if (!selection.Success)
            return Result<TripDto>.Failure(selection.Message);

        var tripNumber = $"TRIP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}";
        var trip = new Trip(tripNumber, request.CustomerId, request.VehicleId, request.DriverId, request.RouteId,
            request.SourceLocation, request.DestinationLocation, request.BookingDate, request.FreightAmount,
            request.LoadWeight, request.WeightUnit, request.TripType, remarks: request.Remarks);
        trip.SetVehicleAttachments(selection.Data!.Attachments);

        await trips.AddAsync(trip, ct);
        var saved = await RecordStatusAsync(trip, "Trip created", "Trip created.", ct);
        return saved.Success ? Result<TripDto>.Ok(mapper.Map<TripDto>(trip), saved.Message) : Result<TripDto>.Failure(saved.Message);
    }

    public async Task<Result<PagedResult<TripDto>>> GetAllAsync(PagedRequest request, CancellationToken ct)
    {
        var page = await trips.GetPageAsync(request, ct);
        return Result<PagedResult<TripDto>>.Ok(new()
        {
            Items = mapper.Map<List<TripDto>>(page.Items),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        });
    }

    public async Task<Result<TripDetailDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var trip = await trips.GetDetailsAsync(id, ct);
        return trip is null
            ? Result<TripDetailDto>.Failure("Trip not found.")
            : Result<TripDetailDto>.Ok(mapper.Map<TripDetailDto>(trip));
    }

    public async Task<Result> UpdateAsync(Guid id, UpdateTripRequest request, CancellationToken ct)
    {
        var trip = await trips.GetWithAttachmentsAsync(id, ct);
        if (trip is null)
            return Result.Failure("Trip not found.");
        if (trip.TripStatus != TripStatusEnum.Planned)
            return Result.Failure("Only planned trips can be updated.");

        var validation = await ValidatePlanAsync(request, false, ct);
        if (!validation.Success)
            return validation;

        var attached = request.AttachedVehicleIds ?? AttachmentIds(trip);
        var selection = await SelectVehiclesAsync(request.VehicleId, attached, request.VehicleId == trip.VehicleId, false, ct);
        if (!selection.Success)
            return selection;

        trip.Update(request.CustomerId, request.VehicleId, request.DriverId, request.RouteId, request.SourceLocation,
            request.DestinationLocation, request.FreightAmount, request.LoadWeight, request.WeightUnit, request.TripType, request.Remarks);
        trip.SetVehicleAttachments(selection.Data!.Attachments);
        return await SaveAsync("Trip updated.", ct);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        var trip = await trips.GetByIdAsync(id, ct);
        if (trip is null)
            return Result.Failure("Trip not found.");
        if (trip.TripStatus != TripStatusEnum.Planned)
            return Result.Failure("Only planned trips can be deleted.");

        trip.SoftDelete();
        return await SaveAsync("Trip deleted.", ct);
    }

    public async Task<Result> StartTripAsync(Guid id, StartTripRequest request, CancellationToken ct)
    {
        var trip = await trips.GetWithAttachmentsAsync(id, ct);
        if (trip is null)
            return Result.Failure("Trip not found.");
        if (trip.TripStatus != TripStatusEnum.Planned)
            return Result.Failure("Only planned trips can be started.");
        if (!await IsOdometerForVehicleAsync(request.StartOdometerHistoryId, trip.VehicleId, ct))
            return Result.Failure("Choose a start odometer reading for the trip's primary vehicle.");

        var selection = await SelectVehiclesAsync(trip.VehicleId, AttachmentIds(trip), true, true, ct);
        if (!selection.Success)
            return selection;

        var driver = await drivers.GetByIdAsync(trip.DriverId, ct);
        if (driver is null || !driver.IsActive || driver.DriverStatus != DriverStatusEnum.Available)
            return Result.Failure("The assigned driver is unavailable.");

        trip.StartTrip(request.StartOdometerHistoryId, request.ActualStartDate);
        SetVehicleStatus(selection.Data!, VehicleStatusEnum.OnTrip);
        driver.ChangeStatus(DriverStatusEnum.OnTrip);
        return await RecordStatusAsync(trip, "Trip started", "Trip started successfully.", ct);
    }

    public async Task<Result> CompleteTripAsync(Guid id, CompleteTripRequest request, CancellationToken ct)
    {
        var trip = await trips.GetWithAttachmentsAsync(id, ct);
        if (trip is null)
            return Result.Failure("Trip not found.");
        if (trip.TripStatus != TripStatusEnum.InTransit)
            return Result.Failure("Trip is not in progress.");
        if (!await IsOdometerForVehicleAsync(request.EndOdometerHistoryId, trip.VehicleId, ct))
            return Result.Failure("Choose an end odometer reading for the trip's primary vehicle.");

        var selection = await SelectVehiclesAsync(trip.VehicleId, AttachmentIds(trip), true, false, ct);
        if (!selection.Success)
            return selection;
        var fleet = selection.Data!;
        if (request.ActualFuelLiters is < 0 || (!fleet.Primary.UsesFuel && request.ActualFuelLiters is > 0))
            return Result.Failure("Enter a nonnegative fuel reading for a vehicle that uses recorded fuel.");

        trip.CompleteTrip(request.EndOdometerHistoryId, request.ActualEndDate, request.ActualDistanceKm,
            fleet.Primary.UsesFuel ? request.ActualFuelLiters : null, request.ActualTravelHours, request.ActualTollAmount);
        await ReleaseAsync(trip, fleet, ct);
        return await RecordStatusAsync(trip, "Trip completed", "Trip completed successfully.", ct);
    }

    public async Task<Result> AddAdvanceAsync(Guid id, AddAdvanceRequest request, CancellationToken ct)
    {
        var trip = await trips.GetByIdAsync(id, ct);
        if (trip is null)
            return Result.Failure("Trip not found.");

        trip.AddAdvance(request.Amount);
        return await SaveAsync("Advance added successfully.", ct);
    }

    public async Task<Result> CancelTripAsync(Guid id, CancelTripRequest request, CancellationToken ct)
    {
        var trip = await trips.GetWithAttachmentsAsync(id, ct);
        if (trip is null)
            return Result.Failure("Trip not found.");
        if (trip.TripStatus is TripStatusEnum.Completed or TripStatusEnum.Cancelled)
            return Result.Failure("Completed or cancelled trips cannot be cancelled.");

        if (trip.TripStatus == TripStatusEnum.InTransit)
        {
            var selection = await SelectVehiclesAsync(trip.VehicleId, AttachmentIds(trip), true, false, ct);
            if (!selection.Success)
                return selection;
            await ReleaseAsync(trip, selection.Data!, ct);
        }

        trip.Cancel(request.Remarks);
        return await RecordStatusAsync(trip, request.Remarks, "Trip cancelled successfully.", ct);
    }

    private async Task<Result> ValidatePlanAsync(TripRequestBase request, bool requireDriverAvailable, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.SourceLocation) || string.IsNullOrWhiteSpace(request.DestinationLocation))
            return Result.Failure("Trip origin and destination are required.");
        if (request.FreightAmount < 0 || request.LoadWeight is < 0)
            return Result.Failure("Trip charge and cargo weight must be nonnegative.");
        if (request.LoadWeight.HasValue != request.WeightUnit.HasValue ||
            (request.WeightUnit.HasValue && !Enum.IsDefined(request.WeightUnit.Value)))
            return Result.Failure("Provide both cargo weight and a valid unit, or clear both fields.");
        if (!await customers.ExistsAsync(customer => customer.Id == request.CustomerId, ct))
            return Result.Failure("Customer not found.");
        var driver = await drivers.GetByIdAsync(request.DriverId, ct);
        if (driver is null || !driver.IsActive || (requireDriverAvailable && driver.DriverStatus != DriverStatusEnum.Available))
            return Result.Failure("The selected driver is unavailable.");
        return Result.Ok();
    }

    private async Task<Result<TripFleet>> SelectVehiclesAsync(
        Guid primaryId, IReadOnlyList<Guid> attachedIds, bool allowLegacyPrimary, bool requireAvailable, CancellationToken ct)
    {
        if (attachedIds.Contains(primaryId) || attachedIds.Distinct().Count() != attachedIds.Count)
            return Result<TripFleet>.Failure("Choose distinct attachments that differ from the primary vehicle.");

        var selected = await vehicles.ListByIdsAsync([primaryId, .. attachedIds], ct);
        var primary = selected.Find(vehicle => vehicle.Id == primaryId);
        if (primary is null || selected.Count != attachedIds.Count + 1)
            return Result<TripFleet>.Failure("A selected vehicle was not found.");
        if (primary.IsTowable && (!allowLegacyPrimary || attachedIds.Count > 0))
            return Result<TripFleet>.Failure("Choose a powered vehicle to operate this trip.");
        var attachments = selected.Where(vehicle => vehicle.Id != primaryId).ToArray();
        if (attachments.Any(vehicle => !vehicle.IsTowable))
            return Result<TripFleet>.Failure("Only trailers and containers can be attached to a trip.");
        if (selected.Any(vehicle => !vehicle.IsActive || (requireAvailable && vehicle.VehicleStatus != VehicleStatusEnum.Available)))
            return Result<TripFleet>.Failure("The primary vehicle or one of the attachments is unavailable.");

        return Result<TripFleet>.Ok(new TripFleet(primary, attachments));
    }

    private async Task ReleaseAsync(Trip trip, TripFleet fleet, CancellationToken ct)
    {
        SetVehicleStatus(fleet, VehicleStatusEnum.Available);
        var driver = await drivers.GetByIdAsync(trip.DriverId, ct);
        if (driver?.DriverStatus == DriverStatusEnum.OnTrip)
            driver.ChangeStatus(DriverStatusEnum.Available);
    }

    private static Guid[] AttachmentIds(Trip trip) => trip.VehicleAttachments.Select(attachment => attachment.VehicleId).ToArray();

    private Task<bool> IsOdometerForVehicleAsync(Guid? odometerId, Guid vehicleId, CancellationToken ct) =>
        odometerId is { } id
            ? odometers.ExistsAsync(reading => reading.Id == id && reading.VehicleId == vehicleId, ct)
            : Task.FromResult(true);

    private static void SetVehicleStatus(TripFleet fleet, VehicleStatusEnum status)
    {
        fleet.Primary.ChangeStatus(status);
        foreach (var attachment in fleet.Attachments)
            attachment.ChangeStatus(status);
    }

    private async Task<Result> RecordStatusAsync(Trip trip, string? remarks, string message, CancellationToken ct)
    {
        await history.AddAsync(new TripStatusHistory(trip.Id, trip.TripStatus, remarks), ct);
        return await SaveAsync(message, ct);
    }

    private async Task<Result> SaveAsync(string message, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return Result.Ok(message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The trip, driver, or a selected vehicle changed. Reload and try again.");
        }
    }

    private sealed record TripFleet(Vehicle Primary, Vehicle[] Attachments);
}
