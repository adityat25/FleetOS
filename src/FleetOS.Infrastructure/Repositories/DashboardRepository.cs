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
            .GroupBy(vehicle => vehicle.IsActive ? vehicle.VehicleStatus : VehicleStatusEnum.Inactive)
            .Select(group => new DashboardVehicleStatusDto
            {
                Status = group.Key.ToString(),
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);

    public Task<List<DashboardDriverStatusDto>> ListDriverStatusAsync(CancellationToken cancellationToken) =>
        context.Drivers.AsNoTracking()
            .GroupBy(driver => driver.IsActive ? driver.DriverStatus : DriverStatusEnum.Inactive)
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
        PagedRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var oldestCalculation = now.AddDays(-2);

        // Include deleted inputs for change detection. Filter deleted vehicles and predictions explicitly.
        var query = context.Vehicles.IgnoreQueryFilters().AsNoTracking()
            .Where(vehicle => !vehicle.IsDeleted)
            .SelectMany(vehicle => vehicle.MaintenancePredictions
                    .Where(prediction => !prediction.IsDeleted)
                    .OrderByDescending(prediction => prediction.GeneratedAt)
                    .ThenByDescending(prediction => prediction.Id)
                    .Take(1),
                (vehicle, prediction) => new
                {
                    Vehicle = vehicle,
                    Prediction = prediction,
                    OdometerReadingDate = vehicle.OdometerHistories
                        .Where(reading => !reading.IsDeleted && reading.ReadingDate <= now)
                        .Max(reading => (DateTime?)reading.ReadingDate),
                    IsStale = prediction.InputsCapturedAt == null ||
                        prediction.InputsCapturedAt < oldestCalculation ||
                        vehicle.OdometerHistories.Any(reading =>
                            reading.CreatedAt > prediction.InputsCapturedAt ||
                            reading.UpdatedAt > prediction.InputsCapturedAt ||
                            (!reading.IsDeleted && reading.ReadingDate > prediction.InputsCapturedAt && reading.ReadingDate <= now)) ||
                        vehicle.ServiceHistories.Any(service =>
                            service.CreatedAt > prediction.InputsCapturedAt ||
                            service.UpdatedAt > prediction.InputsCapturedAt ||
                            (!service.IsDeleted && service.ServiceDate > prediction.InputsCapturedAt && service.ServiceDate <= now)) ||
                        vehicle.VehicleBreakdowns.Any(breakdown =>
                            breakdown.CreatedAt > prediction.InputsCapturedAt ||
                            breakdown.UpdatedAt > prediction.InputsCapturedAt ||
                            (!breakdown.IsDeleted && breakdown.BreakdownDate > prediction.InputsCapturedAt && breakdown.BreakdownDate <= now))
                });

        return query.Select(row => new DashboardMaintenancePredictionDto
            {
                VehicleId = row.Vehicle.Id,
                VehicleNumber = row.Vehicle.VehicleNumber,
                PredictedServiceDate = row.IsStale ? null : row.Prediction.PredictedServiceDate,
                RiskScore = row.IsStale ? null : row.Prediction.RiskScore,
                PredictionReason = row.IsStale
                    ? "Prediction needs recalculation."
                    : row.Prediction.EstimatedRemainingKm > 0
                        ? row.Prediction.PredictionReason.Replace("Service interval exceeded.", "Service due within 1,000 km.")
                        : row.Prediction.PredictionReason,
                EstimatedRemainingKm = row.IsStale ? null : row.Prediction.EstimatedRemainingKm,
                OdometerReadingDate = row.OdometerReadingDate,
                GeneratedAt = row.Prediction.GeneratedAt,
                IsStale = row.IsStale
            })
            .OrderByDescending(prediction => prediction.RiskScore)
            .ThenBy(prediction => prediction.PredictedServiceDate)
            .ThenBy(prediction => prediction.VehicleNumber)
            .ToPageAsync(request, cancellationToken);
    }
}
