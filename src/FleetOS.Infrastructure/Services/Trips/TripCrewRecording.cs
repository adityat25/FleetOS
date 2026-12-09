using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Application.Models;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Trips;

internal static class TripCrewRecording
{
    public static async Task<Result> CaptureAsync(FleetDbContext db, Trip trip, DateOnly workedOn,
        IReadOnlyCollection<Guid>? selectedIds, CancellationToken ct)
    {
        var regular = await db.VehicleCrewAssignments.AsNoTracking()
            .Where(x => x.VehicleId == trip.VehicleId && x.AssignedOn <= workedOn &&
                (x.ReleasedOn == null || x.ReleasedOn > workedOn))
            .Select(x => new { x.CrewMemberId, x.Role })
            .ToDictionaryAsync(x => x.CrewMemberId, x => x.Role, ct);

        var ids = selectedIds?.Distinct().ToArray() ?? regular.Keys.ToArray();
        if (ids.Length == 0)
            return Result.Ok();

        var crew = await db.VehicleCrewMembers.AsNoTracking().Where(x => ids.Contains(x.Id) && x.IsActive)
            .Select(x => new
            {
                x.Id, x.Name, x.DefaultRole,
                Rate = db.VehicleCrewPayRates.Where(rate => rate.CrewMemberId == x.Id && rate.EffectiveFrom <= workedOn)
                    .OrderByDescending(rate => rate.EffectiveFrom)
                    .Select(rate => new { rate.PayBasis, rate.Amount }).FirstOrDefault()
            }).ToListAsync(ct);
        if (crew.Count != ids.Length || crew.Any(x => !regular.ContainsKey(x.Id) && x.DefaultRole == null))
            return Result.Failure("Choose active crew members with a default role.");

        db.TripCrewMembers.AddRange(crew.Select(x => new TripCrewMember(trip.Id, x.Id, x.Name,
            regular.TryGetValue(x.Id, out var role) ? role : x.DefaultRole!.Value,
            x.Rate?.PayBasis == VehicleCrewPayBasis.PerTrip ? x.Rate.Amount : null)));
        return Result.Ok();
    }

    public static async Task AddExpensesAsync(FleetDbContext db, Trip trip, DateTime expenseDate, CancellationToken ct)
    {
        var crew = await db.TripCrewMembers.AsNoTracking()
            .Where(x => x.TripId == trip.Id && x.PerTripPay > 0)
            .Select(x => new { x.Name, x.Role, x.PerTripPay })
            .ToListAsync(ct);
        db.TripExpenses.AddRange(crew.Select(x => new TripExpense(trip.Id, TripExpenseTypeEnum.CrewPay, expenseDate,
            x.PerTripPay!.Value, $"{x.Name} · {x.Role} per-trip pay", null)));
    }

    public static Task<List<TripCrewMemberDto>> ReadAsync(FleetDbContext db, Guid tripId, CancellationToken ct) =>
        db.TripCrewMembers.AsNoTracking().Where(x => x.TripId == tripId).OrderBy(x => x.Role).ThenBy(x => x.Name)
            .Select(x => new TripCrewMemberDto(x.Id, x.Name, x.Role)).ToListAsync(ct);
}
