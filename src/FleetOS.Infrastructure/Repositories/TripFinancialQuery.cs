using FleetOS.Domain.Entities.Trips;
using FleetOS.Infrastructure.Persistence;

namespace FleetOS.Infrastructure.Repositories;

internal static class TripFinancialQuery
{
    public static IQueryable<TripWithExpense> WithExpenses(FleetDbContext context, IQueryable<Trip> trips)
    {
        // SQL Server requires the per-trip expense total before applying an aggregate across trips.
        var totals = context.TripExpenses
            .GroupBy(expense => expense.TripId)
            .Select(group => new { TripId = group.Key, Amount = (decimal?)group.Sum(expense => expense.Amount) });

        return from trip in trips
               join total in totals on trip.Id equals total.TripId into tripTotals
               from total in tripTotals.DefaultIfEmpty()
               select new TripWithExpense { Trip = trip, Expense = total.Amount ?? 0m };
    }

    internal sealed class TripWithExpense
    {
        public required Trip Trip { get; init; }
        public decimal Expense { get; init; }
    }
}
