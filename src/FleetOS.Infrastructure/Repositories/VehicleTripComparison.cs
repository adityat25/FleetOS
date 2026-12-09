using System.Data;
using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Features.Analytics.Interfaces;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class VehicleTripComparison(FleetDbContext db, FleetCalendar calendar) : IVehicleTripComparison
{
    public BookingPeriod PreviousMonth
    {
        get
        {
            var current = CurrentMonth.From;
            return new(current.AddMonths(-1), current);
        }
    }

    public BookingPeriod CurrentMonth
    {
        get
        {
            var today = calendar.Today;
            var start = new DateOnly(today.Year, today.Month, 1);
            return new(start, start.AddMonths(1));
        }
    }

    public bool IsValid(BookingPeriod period) => period.From >= new DateOnly(1990, 1, 1) &&
        period.Until > period.From && period.Until.DayNumber - period.From.DayNumber <= 366;

    public async Task<VehicleTripComparisonDto> ReadAsync(VehicleTripComparisonQuery request, CancellationToken ct)
    {
        if (!IsValid(request.Period))
            throw new ArgumentException("Choose a booking period from 1 to 366 days.", nameof(request));

        // BookingDate is written as a UTC instant by the Angular booking form and stored in datetime2.
        var start = calendar.UtcStart(request.Period.From);
        var end = calendar.UtcStart(request.Period.Until);
        var vehicles = db.Vehicles.AsNoTracking();
        if (request.VehicleId is { } id)
            vehicles = vehicles.Where(vehicle => vehicle.Id == id);
        if (request.VehicleType is { } type)
            vehicles = vehicles.Where(vehicle => vehicle.VehicleType == type);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var trips = db.Trips.AsNoTracking().Where(trip => trip.TripStatus == TripStatusEnum.Completed &&
            trip.BookingDate >= start && trip.BookingDate < end &&
            vehicles.Any(vehicle => vehicle.Id == trip.VehicleId));
        var totals = TripFinancialQuery.WithExpenses(db, trips).GroupBy(x => x.Trip.VehicleId)
            .Select(group => new
            {
                VehicleId = group.Key,
                Count = (int?)group.Count(),
                Freight = group.Sum(x => x.Trip.FreightAmount),
                Expenses = group.Sum(x => x.Expense)
            });

        var matchingPurchases = db.FuelEntries.AsNoTracking()
            .GroupBy(entry => new { entry.TripId, entry.VehicleId })
            .Select(group => new { group.Key.TripId, group.Key.VehicleId, Fuel = group.Sum(entry => entry.TotalAmount) });
        var fuelTotals = (from trip in trips
                          where trip.ActualDistanceKm > 0
                          join purchase in matchingPurchases on new { TripId = trip.Id, trip.VehicleId }
                              equals new { purchase.TripId, purchase.VehicleId }
                          select new { trip.VehicleId, trip.ActualDistanceKm, purchase.Fuel })
            .GroupBy(x => x.VehicleId)
            .Select(group => new
            {
                VehicleId = group.Key,
                Count = (int?)group.Count(),
                Distance = group.Sum(x => x.ActualDistanceKm),
                Cost = group.Sum(x => x.Fuel)
            });

        var rows = from vehicle in vehicles
                   join trip in totals on vehicle.Id equals trip.VehicleId into tripRows
                   from trip in tripRows.DefaultIfEmpty()
                   join fuel in fuelTotals on vehicle.Id equals fuel.VehicleId into fuelRows
                   from fuel in fuelRows.DefaultIfEmpty()
                   where request.VehicleId.HasValue || trip.Count != null
                   select new
                   {
                       vehicle.Id,
                       vehicle.VehicleNumber,
                       vehicle.RegistrationNumber,
                       TripCount = (int?)trip.Count ?? 0,
                       Freight = (decimal?)trip.Freight,
                       Expenses = (decimal?)trip.Expenses,
                       Profit = (decimal?)trip.Freight - trip.Expenses,
                       FuelCount = (int?)fuel.Count ?? 0,
                       Distance = (decimal?)fuel.Distance,
                       FuelCost = (decimal?)fuel.Cost,
                       FuelPerKm = (decimal?)fuel.Cost / fuel.Distance
                   };

        var ranked = rows.OrderBy(x => request.IncludeProfit ? x.Profit == null : x.FuelPerKm == null);
        var selected = (request.HighestFirst
                ? ranked.ThenByDescending(x => request.IncludeProfit ? x.Profit : x.FuelPerKm)
                : ranked.ThenBy(x => request.IncludeProfit ? x.Profit : x.FuelPerKm))
            .ThenBy(x => x.VehicleNumber).ThenBy(x => x.Id);
        var metrics = await selected.Take(Math.Clamp(request.Limit, 1, 200)).ToListAsync(ct);

        var categories = new Dictionary<Guid, IReadOnlyList<TripCostCategory>>();
        if (request.IncludeProfit && metrics.Count > 0)
        {
            var ids = metrics.Select(x => x.Id).ToArray();
            var expenses = await (from trip in trips
                                  where ids.Contains(trip.VehicleId)
                                  join expense in db.TripExpenses on trip.Id equals expense.TripId
                                  group expense by new { trip.VehicleId, expense.ExpenseType } into category
                                  select new
                                  {
                                      category.Key.VehicleId,
                                      category.Key.ExpenseType,
                                      Amount = category.Sum(expense => expense.Amount)
                                  }).ToListAsync(ct);
            categories = expenses.GroupBy(x => x.VehicleId).ToDictionary(x => x.Key,
                x => (IReadOnlyList<TripCostCategory>)x.OrderBy(item => item.ExpenseType)
                    .Select(item => new TripCostCategory(item.ExpenseType, item.Amount)).ToArray());
        }

        await transaction.CommitAsync(ct);
        var result = metrics.Select(x => new VehicleTripMetric(x.Id, x.VehicleNumber, x.RegistrationNumber,
            x.TripCount, request.IncludeProfit ? x.Freight : null, request.IncludeProfit ? x.Expenses : null,
            request.IncludeProfit ? x.Profit : null,
            request.IncludeProfit && x.Freight > 0 ? x.Profit / x.Freight * 100 : null,
            request.IncludeFuel ? x.FuelCount : 0, request.IncludeFuel ? x.FuelCost : null,
            request.IncludeFuel ? x.Distance : null,
            request.IncludeFuel && x.Distance > 0 ? x.FuelCost / x.Distance : null,
            categories.GetValueOrDefault(x.Id) ?? [])).ToList();
        return new(request.Period, "Completed trips by fleet-local booking date", "INR",
            request.IncludeProfit, request.IncludeFuel, result);
    }
}
