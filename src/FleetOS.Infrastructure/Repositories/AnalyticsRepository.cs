using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class AnalyticsRepository(FleetDbContext context) : IAnalyticsRepository
{
    public Task<List<FuelConsumptionDto>> ListFuelConsumptionAsync(CancellationToken cancellationToken) =>
        context.Vehicles.AsNoTracking()
            .Where(vehicle => vehicle.FuelEntries.Any())
            .Select(vehicle => new FuelConsumptionDto
            {
                VehicleId = vehicle.Id,
                VehicleNumber = vehicle.VehicleNumber,
                TotalDistanceKm = vehicle.Trips.Sum(trip => trip.ActualDistanceKm),
                TotalFuelLiters = vehicle.FuelEntries.Sum(entry => entry.QuantityLiters)
            })
            .ToListAsync(cancellationToken);

    public Task<List<FuelCostDto>> ListFuelCostsAsync(CancellationToken cancellationToken) =>
        context.Vehicles.AsNoTracking()
            .Where(vehicle => vehicle.FuelEntries.Any())
            .Select(vehicle => new
            {
                vehicle.Id,
                vehicle.VehicleNumber,
                DistanceKm = vehicle.Trips.Sum(trip => trip.ActualDistanceKm),
                FuelCost = vehicle.FuelEntries.Sum(entry => entry.TotalAmount)
            })
            .Select(vehicle => new FuelCostDto
            {
                VehicleId = vehicle.Id,
                VehicleNumber = vehicle.VehicleNumber,
                TotalFuelCost = vehicle.FuelCost,
                FuelCostPerKm = vehicle.DistanceKm == 0 ? 0 : vehicle.FuelCost / vehicle.DistanceKm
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
                BreakdownCount = driver.Trips.SelectMany(trip => trip.VehicleBreakdowns).Count(),
                DistanceKm = driver.Trips.Sum(trip => trip.ActualDistanceKm),
                FuelDistanceKm = driver.Trips.Where(trip => trip.ActualFuelLiters > 0).Sum(trip => trip.ActualDistanceKm),
                FuelLiters = driver.Trips.Sum(trip => trip.ActualFuelLiters)
            })
            .Select(driver => new DriverScoreDto
            {
                DriverId = driver.Id,
                DriverName = driver.DriverName,
                CompletedTrips = driver.CompletedTrips,
                BreakdownCount = driver.BreakdownCount,
                TotalDistanceKm = driver.DistanceKm,
                FuelEfficiency = driver.FuelLiters > 0 ? driver.FuelDistanceKm / driver.FuelLiters : null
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
        context.Trips.Where(trip => trip.ActualFuelLiters > 0)
            .SumAsync(trip => (decimal?)trip.ActualDistanceKm, cancellationToken);

    public Task<decimal?> SumTripFuelAsync(CancellationToken cancellationToken) =>
        context.Trips.Where(trip => trip.ActualFuelLiters > 0).SumAsync(trip => trip.ActualFuelLiters, cancellationToken);
}
