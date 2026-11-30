using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class AnalyticsRepository(FleetDbContext context) : IAnalyticsRepository
{
    public Task<List<FuelConsumptionDto>> ListFuelConsumptionAsync(CancellationToken cancellationToken) =>
        context.Trucks.AsNoTracking()
            .Select(truck => new FuelConsumptionDto
            {
                TruckId = truck.Id,
                TruckNumber = truck.TruckNumber,
                TotalDistanceKm = truck.Trips.Sum(trip => trip.ActualDistanceKm),
                TotalFuelLiters = truck.FuelEntries.Sum(entry => entry.QuantityLiters)
            })
            .ToListAsync(cancellationToken);

    public Task<List<FuelCostDto>> ListFuelCostsAsync(CancellationToken cancellationToken) =>
        context.Trucks.AsNoTracking()
            .Select(truck => new
            {
                truck.Id,
                truck.TruckNumber,
                DistanceKm = truck.Trips.Sum(trip => trip.ActualDistanceKm),
                FuelCost = truck.FuelEntries.Sum(entry => entry.TotalAmount)
            })
            .Select(truck => new FuelCostDto
            {
                TruckId = truck.Id,
                TruckNumber = truck.TruckNumber,
                TotalFuelCost = truck.FuelCost,
                FuelCostPerKm = truck.DistanceKm == 0 ? 0 : truck.FuelCost / truck.DistanceKm
            })
            .ToListAsync(cancellationToken);

    public Task<List<TripProfitabilityDto>> ListTripProfitabilityAsync(CancellationToken cancellationToken) =>
        TripFinancialQuery.WithExpenses(context, context.Trips.AsNoTracking())
            .Select(row => new TripProfitabilityDto
            {
                TripId = row.Trip.Id,
                TripNumber = row.Trip.TripNumber,
                CustomerName = row.Trip.Customer.CustomerName,
                Revenue = row.Trip.FreightAmount,
                Expense = row.Expense,
                Profit = row.Trip.FreightAmount - row.Expense,
                ProfitMargin = row.Trip.FreightAmount == 0
                    ? 0
                    : (row.Trip.FreightAmount - row.Expense) / row.Trip.FreightAmount * 100
            })
            .OrderByDescending(row => row.Profit)
            .ToListAsync(cancellationToken);

    public Task<List<DriverScoreDto>> ListDriverScoresAsync(CancellationToken cancellationToken) =>
        context.Drivers.AsNoTracking()
            .Select(driver => new
            {
                driver.Id,
                driver.DriverName,
                CompletedTrips = driver.Trips.Count(trip => trip.TripStatus == TripStatusEnum.Completed),
                BreakdownCount = driver.Trips.SelectMany(trip => trip.TruckBreakdowns).Count(),
                DistanceKm = driver.Trips.Sum(trip => trip.ActualDistanceKm),
                FuelLiters = driver.Trips.Sum(trip => trip.ActualFuelLiters)
            })
            .Select(driver => new DriverScoreDto
            {
                DriverId = driver.Id,
                DriverName = driver.DriverName,
                CompletedTrips = driver.CompletedTrips,
                BreakdownCount = driver.BreakdownCount,
                TotalDistanceKm = driver.DistanceKm,
                FuelEfficiency = driver.FuelLiters == 0 ? 0 : driver.DistanceKm / driver.FuelLiters
            })
            .ToListAsync(cancellationToken);

    public Task<decimal?> SumTripRevenueAsync(CancellationToken cancellationToken) =>
        context.Trips.SumAsync(trip => (decimal?)trip.FreightAmount, cancellationToken);

    public Task<decimal?> AverageTripProfitMarginAsync(CancellationToken cancellationToken) =>
        TripFinancialQuery.WithExpenses(context, context.Trips)
            .AverageAsync(row => (decimal?)(row.Trip.FreightAmount == 0
                ? 0
                : (row.Trip.FreightAmount - row.Expense) / row.Trip.FreightAmount * 100), cancellationToken);

    public Task<decimal?> SumTripDistanceAsync(CancellationToken cancellationToken) =>
        context.Trips.SumAsync(trip => (decimal?)trip.ActualDistanceKm, cancellationToken);

    public Task<decimal?> SumTripFuelAsync(CancellationToken cancellationToken) =>
        context.Trips.SumAsync(trip => (decimal?)trip.ActualFuelLiters, cancellationToken);
}
