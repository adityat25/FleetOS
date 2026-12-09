using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal static class VehicleCrewCosts
{
    public static async Task<List<CrewCostMonth>> ReadAsync(FleetDbContext db, IQueryable<Vehicle> vehicles,
        DateOnly from, DateOnly until, CancellationToken ct)
    {
        if (until <= from)
            return [];

        var duty = await db.VehicleCrewDuties.AsNoTracking()
            .Where(x => x.DutyOn >= from && x.DutyOn < until && vehicles.Any(v => v.Id == x.VehicleId))
            .Select(x => new { x.VehicleId, x.DutyOn, x.Amount }).ToListAsync(ct);
        var costs = duty.GroupBy(x => (x.VehicleId, MonthStart(x.DutyOn)))
            .ToDictionary(x => x.Key, x => new CrewCost(x.Sum(row => row.Amount), 0));

        var assignments = await db.VehicleCrewAssignments.AsNoTracking()
            .Where(x => x.AssignedOn < until && (x.ReleasedOn == null || x.ReleasedOn > from) &&
                vehicles.Any(v => v.Id == x.VehicleId) && db.VehicleCrewPayRates.Any(rate =>
                    rate.CrewMemberId == x.CrewMemberId && rate.PayBasis == VehicleCrewPayBasis.Monthly &&
                    rate.EffectiveFrom < until))
            .Select(x => new { x.VehicleId, x.CrewMemberId, x.AssignedOn, x.ReleasedOn }).ToListAsync(ct);

        if (assignments.Count > 0)
        {
            var ids = assignments.Select(x => x.CrewMemberId).Distinct().ToArray();
            var rates = await db.VehicleCrewPayRates.AsNoTracking()
                .Where(x => ids.Contains(x.CrewMemberId) && x.EffectiveFrom < until)
                .OrderBy(x => x.EffectiveFrom).ToListAsync(ct);
            var byPerson = rates.ToLookup(x => x.CrewMemberId);
            foreach (var assignment in assignments)
            {
                var versions = byPerson[assignment.CrewMemberId].ToArray();
                var first = Later(assignment.AssignedOn, from);
                var end = Earlier(assignment.ReleasedOn ?? until, until);
                for (var index = 0; index < versions.Length; index++)
                {
                    var rate = versions[index];
                    if (rate.PayBasis != VehicleCrewPayBasis.Monthly)
                        continue;

                    var start = Later(first, rate.EffectiveFrom);
                    var stop = index + 1 < versions.Length ? Earlier(end, versions[index + 1].EffectiveFrom) : end;
                    while (start < stop)
                    {
                        var month = MonthStart(start);
                        var through = Earlier(stop, month.AddMonths(1));
                        var days = DateTime.DaysInMonth(month.Year, month.Month);
                        // The rounded cumulative share makes a full month reconcile to its agreed rate.
                        var amount = Portion(rate.Amount, through.DayNumber - month.DayNumber, days) -
                            Portion(rate.Amount, start.DayNumber - month.DayNumber, days);
                        var key = (assignment.VehicleId, month);
                        var existing = costs.GetValueOrDefault(key);
                        costs[key] = existing with { Monthly = existing.Monthly + amount };
                        start = through;
                    }
                }
            }
        }

        return costs.Select(x => new CrewCostMonth(x.Key.Item1, x.Key.Item2, x.Value)).ToList();
    }

    private static DateOnly MonthStart(DateOnly date) => new(date.Year, date.Month, 1);
    private static DateOnly Earlier(DateOnly left, DateOnly right) => left < right ? left : right;
    private static DateOnly Later(DateOnly left, DateOnly right) => left > right ? left : right;
    private static decimal Portion(decimal amount, int elapsedDays, int days) =>
        decimal.Round(amount * elapsedDays / days, 2, MidpointRounding.AwayFromZero);
}

internal readonly record struct CrewCost(decimal Daily, decimal Monthly)
{
    public decimal Total => Daily + Monthly;
}

internal sealed record CrewCostMonth(Guid VehicleId, DateOnly Month, CrewCost Cost);
