using System.Data;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

internal sealed class VehicleCrewService(FleetDbContext db, FleetCalendar calendar) : IVehicleCrewService
{
    public async Task<VehicleCrewRosterDto?> GetRosterAsync(Guid vehicleId, bool includeAvailableMembers, CancellationToken ct)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == vehicleId, ct);
        if (vehicle is null)
            return null;

        var crew = await db.VehicleCrewAssignments.AsNoTracking()
            .Where(x => x.VehicleId == vehicleId)
            .Select(x => new VehicleCrewAssignmentDto(x.Id, x.CrewMember.Name, x.Role, x.AssignedOn, x.ReleasedOn,
                db.VehicleCrewPayRates.Any(rate => rate.CrewMemberId == x.CrewMemberId && rate.PayBasis == VehicleCrewPayBasis.Daily)))
            .ToListAsync(ct);
        var driverAssignments = await (
            from assignment in db.DriverAssignments.AsNoTracking()
            join driver in db.Drivers.IgnoreQueryFilters() on assignment.DriverId equals driver.Id
            where assignment.VehicleId == vehicleId
            select new { assignment.Id, driver.DriverName, assignment.AssignedDate, assignment.ReleasedDate })
            .ToListAsync(ct);
        crew.AddRange(driverAssignments.Select(x => new VehicleCrewAssignmentDto(x.Id, x.DriverName, VehicleCrewRole.Driver,
            calendar.LocalDate(x.AssignedDate), x.ReleasedDate is { } released ? calendar.LocalDate(released) : null)));

        var canAssign = CanAssign(vehicle);
        var availableMembers = canAssign && includeAvailableMembers
            ? await db.VehicleCrewMembers.AsNoTracking()
                .Where(x => x.IsActive && x.DefaultRole.HasValue && !db.VehicleCrewAssignments.Any(a => a.CrewMemberId == x.Id && a.ReleasedOn == null))
                .OrderBy(x => x.Name).ThenBy(x => x.Id)
                .Select(x => new VehicleCrewMemberOption(x.Id, x.Name, x.DefaultRole))
                .ToListAsync(ct)
            : [];

        return new VehicleCrewRosterDto(calendar.Today, canAssign,
            crew.OrderBy(x => x.ReleasedOn.HasValue).ThenByDescending(x => x.AssignedOn)
                .ThenBy(x => x.Role).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Id).ToList(),
            availableMembers, includeAvailableMembers ? await GetRecentDutyAsync(vehicleId, ct) : []);
    }

    public async Task<Result<Guid>> AssignAsync(Guid vehicleId, AssignVehicleCrewRequest request, string actor, CancellationToken ct)
    {
        if (request.Role is not (VehicleCrewRole.Conductor or VehicleCrewRole.Cleaner))
            return Result<Guid>.Failure("Choose Conductor or Cleaner.");
        if (request.AssignedOn is not { } assignedOn || assignedOn == default || assignedOn > calendar.Today)
            return Result<Guid>.Failure("Enter an assignment date on or before today.");

        var name = request.NewMemberName?.Trim();
        if (request.CrewMemberId.HasValue == !string.IsNullOrEmpty(name))
            return Result<Guid>.Failure("Select an existing crew member or enter one new name.");
        if (name?.Length > VehicleCrewMember.NameMaxLength)
            return Result<Guid>.Failure("Enter a crew member name of up to 150 characters.");

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == vehicleId, ct);
            if (vehicle is null || !CanAssign(vehicle))
                return Result<Guid>.Failure("Choose an active powered vehicle.");

            var memberId = request.CrewMemberId;
            if (memberId is { } existingId)
            {
                if (!await db.VehicleCrewMembers.AnyAsync(x => x.Id == existingId && x.IsActive, ct))
                    return Result<Guid>.Failure("The selected crew member is unavailable.");

                if (await db.VehicleCrewAssignments.AnyAsync(x =>
                        x.CrewMemberId == existingId && (x.ReleasedOn == null || x.ReleasedOn > assignedOn), ct))
                    return Result<Guid>.Failure("This crew member already has an assignment that overlaps that date.");
            }
            else
            {
                var member = new VehicleCrewMember(name!, request.Role, actor);
                db.VehicleCrewMembers.Add(member);
                memberId = member.Id;
            }

            var assignment = new VehicleCrewAssignment(vehicleId, memberId.Value, request.Role, assignedOn, actor);
            db.VehicleCrewAssignments.Add(assignment);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Result<Guid>.Ok(assignment.Id, "Crew member assigned.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Result<Guid>.Failure("This crew member already has an active assignment.");
        }
        catch (SqlException error) when (error.Number == 1205)
        {
            return Result<Guid>.Failure("The roster changed. Reload it and try again.");
        }
    }

    public async Task<Result> ReleaseAsync(Guid vehicleId, Guid assignmentId, ReleaseVehicleCrewRequest request, string actor, CancellationToken ct)
    {
        if (request.ReleasedOn is not { } releasedOn || releasedOn == default || releasedOn > calendar.Today)
            return Result.Failure("Enter a release date on or before today.");

        var assignment = await db.VehicleCrewAssignments
            .SingleOrDefaultAsync(x => x.Id == assignmentId && x.VehicleId == vehicleId, ct);
        if (assignment is null)
            return Result.Failure("Crew assignment not found.");
        if (assignment.ReleasedOn.HasValue)
            return Result.Failure("This assignment has already been released.");
        if (releasedOn < assignment.AssignedOn)
            return Result.Failure("The release date must be on or after the assignment date.");

        assignment.Release(releasedOn, actor);
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok("Crew member released.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The assignment changed. Reload it and try again.");
        }
    }

    public async Task<Result> RecordDutyAsync(Guid vehicleId, Guid assignmentId, RecordCrewDutyRequest request, string actor, CancellationToken ct)
    {
        if (request.DutyOn is not { } day || day == default || day > calendar.Today)
            return Result.Failure("Enter a duty day on or before today.");

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var assignment = await db.VehicleCrewAssignments.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == assignmentId && x.VehicleId == vehicleId &&
                    x.AssignedOn <= day && (x.ReleasedOn == null || x.ReleasedOn > day), ct);
            if (assignment is null)
                return Result.Failure("Choose a day this person was assigned to this vehicle.");

            var alreadyRecorded = await db.VehicleCrewDuties.AnyAsync(
                x => x.CrewMemberId == assignment.CrewMemberId && x.DutyOn == day, ct);
            if (alreadyRecorded)
                return Result.Failure("This crew member already has a recorded duty day on that date.");

            var rate = await db.VehicleCrewPayRates.AsNoTracking()
                .Where(x => x.CrewMemberId == assignment.CrewMemberId && x.EffectiveFrom <= day)
                .OrderByDescending(x => x.EffectiveFrom).FirstOrDefaultAsync(ct);
            if (rate?.PayBasis != VehicleCrewPayBasis.Daily)
                return Result.Failure("Set a daily pay rate effective on that date before logging duty.");

            db.VehicleCrewDuties.Add(new VehicleCrewDuty(vehicleId, rate, day, actor));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Result.Ok("Duty day recorded.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Result.Failure("This crew member already has a recorded duty day on that date.");
        }
        catch (SqlException error) when (error.Number == 1205)
        {
            return Result.Failure("The duty register changed. Reload it and try again.");
        }
    }

    public async Task<Result> RemoveDutyAsync(Guid vehicleId, Guid dutyId, string actor, CancellationToken ct)
    {
        var duty = await db.VehicleCrewDuties.SingleOrDefaultAsync(x => x.Id == dutyId && x.VehicleId == vehicleId, ct);
        if (duty is null)
            return Result.Failure("Duty entry not found.");

        duty.SoftDelete(actor);
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok("Duty day removed.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The duty entry changed. Reload and try again.");
        }
    }

    private Task<List<CrewDutyDto>> GetRecentDutyAsync(Guid vehicleId, CancellationToken ct) =>
        db.VehicleCrewDuties.AsNoTracking().Where(x => x.VehicleId == vehicleId)
            .OrderByDescending(x => x.DutyOn).ThenBy(x => x.Id).Take(30)
            .Select(x => new CrewDutyDto(x.Id, x.CrewMember.Name, x.DutyOn, x.Amount)).ToListAsync(ct);

    private static bool CanAssign(Vehicle vehicle) => vehicle.IsActive && !vehicle.IsTowable &&
        vehicle.VehicleStatus is not (VehicleStatusEnum.Inactive or VehicleStatusEnum.Sold);
}
