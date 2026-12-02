using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Dashboard.DTOs;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal sealed class DashboardRepository(FleetDbContext context) : IDashboardRepository
{
    private IQueryable<Trip> CompletedTrips =>
        context.Trips.AsNoTracking().Where(trip => trip.TripStatus == TripStatusEnum.Completed);

    public Task<List<DashboardVehicleStatusDto>> ListVehicleStatusAsync(CancellationToken cancellationToken) =>
        context.Vehicles.AsNoTracking()
            .GroupBy(vehicle => vehicle.VehicleStatus)
            .Select(group => new DashboardVehicleStatusDto
            {
                Status = group.Key.ToString(),
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);

    public Task<List<DashboardDriverStatusDto>> ListDriverStatusAsync(CancellationToken cancellationToken) =>
        context.Drivers.AsNoTracking()
            .GroupBy(driver => driver.DriverStatus)
            .Select(group => new DashboardDriverStatusDto
            {
                Status = group.Key.ToString(),
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);

    public Task<List<DashboardMonthlyProfitDto>> ListMonthlyProfitAsync(CancellationToken cancellationToken) =>
        TripFinancialQuery.WithExpenses(context, CompletedTrips)
            .GroupBy(row => new { row.Trip.BookingDate.Year, row.Trip.BookingDate.Month })
            .OrderBy(group => group.Key.Year)
            .ThenBy(group => group.Key.Month)
            .Select(group => new DashboardMonthlyProfitDto
            {
                Year = group.Key.Year,
                Month = group.Key.Month,
                Revenue = group.Sum(row => row.Trip.FreightAmount),
                Expense = group.Sum(row => row.Expense),
                Profit = group.Sum(row => row.Trip.FreightAmount - row.Expense)
            })
            .ToListAsync(cancellationToken);

    public async Task<List<DashboardRevenueChartDto>> ListRevenueChartAsync(CancellationToken cancellationToken)
    {
        var totals = await CompletedTrips
            .GroupBy(trip => new { trip.BookingDate.Year, trip.BookingDate.Month })
            .Select(group => new { group.Key.Year, group.Key.Month, Amount = group.Sum(trip => trip.FreightAmount) })
            .ToListAsync(cancellationToken);

        return totals
            .Select(total => new DashboardRevenueChartDto
            {
                Month = $"{total.Month:D2}/{total.Year}",
                Amount = total.Amount
            })
            .OrderBy(total => total.Month)
            .ToList();
    }

    public Task<List<DashboardRecentTripDto>> ListRecentTripsAsync(CancellationToken cancellationToken) =>
        context.Trips.AsNoTracking()
            .OrderByDescending(trip => trip.CreatedAt)
            .Take(10)
            .Select(trip => new DashboardRecentTripDto
            {
                TripId = trip.Id,
                TripNumber = trip.TripNumber,
                VehicleNumber = trip.Vehicle.VehicleNumber,
                DriverName = trip.Driver.DriverName,
                CustomerName = trip.Customer.CustomerName,
                Revenue = trip.FreightAmount,
                Status = trip.TripStatus.ToString()
            })
            .ToListAsync(cancellationToken);

    public Task<PagedResult<DashboardMaintenancePredictionDto>> ListMaintenancePredictionsAsync(
        PagedRequest request, CancellationToken cancellationToken) =>
        context.Vehicles.AsNoTracking()
            .SelectMany(vehicle => vehicle.MaintenancePredictions
                    .OrderByDescending(prediction => prediction.GeneratedAt)
                    .ThenByDescending(prediction => prediction.Id)
                    .Take(1),
                (vehicle, prediction) => new DashboardMaintenancePredictionDto
                {
                    VehicleId = vehicle.Id,
                    VehicleNumber = vehicle.VehicleNumber,
                    PredictedServiceDate = prediction.PredictedServiceDate,
                    RiskScore = prediction.RiskScore,
                    // Older runs could flag the interval as exceeded while mileage remained.
                    PredictionReason = prediction.EstimatedRemainingKm > 0
                        ? prediction.PredictionReason.Replace("Service interval exceeded.", "Service due within 1,000 km.")
                        : prediction.PredictionReason,
                    EstimatedRemainingKm = prediction.EstimatedRemainingKm,
                    GeneratedAt = prediction.GeneratedAt
                })
            .OrderByDescending(prediction => prediction.RiskScore)
            .ThenBy(prediction => prediction.PredictedServiceDate)
            .ThenBy(prediction => prediction.VehicleNumber)
            .ToPageAsync(request, cancellationToken);
}
