using FleetOS.Application.Repositories;
using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.BackgroundJobs.Services;

public sealed class MaintenancePredictionService(
    IVehicleRepository vehicles,
    IRepository<MaintenancePrediction> predictions,
    IUnitOfWork unitOfWork) : IMaintenancePredictionService
{
    private const int DefaultServiceIntervalKm = 10_000;
    private const int DefaultDailyKm = 250;
    private const int MileageHistoryDays = 90;

    public async Task GeneratePredictionsAsync()
    {
        var capturedAt = DateTime.UtcNow;
        foreach (var vehicle in await vehicles.ListWithMaintenanceHistoryAsync())
        {
            var readings = vehicle.OdometerHistories
                .Where(reading => reading.ReadingDate <= capturedAt)
                .OrderByDescending(reading => reading.ReadingDate)
                .ThenByDescending(reading => reading.Id)
                .ToList();
            var current = readings.FirstOrDefault();
            var service = vehicle.ServiceHistories
                .Where(record => record.ServiceDate <= capturedAt)
                .OrderByDescending(record => record.ServiceDate)
                .ThenByDescending(record => record.Id)
                .FirstOrDefault();
            var existing = await predictions.FindAsync(prediction => prediction.VehicleId == vehicle.Id);
            if (current is null && service is null && existing is null)
                continue;

            var reasons = new List<string>();
            DateTime? calendarDue = service?.NextServiceDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            if (calendarDue is { } date)
                reasons.Add($"Scheduled date: {date:dd MMM yyyy}.");

            var remainingKm = RemainingKm(vehicle.Id, current, service, calendarDue.HasValue, reasons);
            DateTime? mileageDue = null;
            if (current is not null && remainingKm is { } distance)
            {
                var dailyKm = DefaultDailyKm;
                if (distance > 0)
                {
                    var previous = readings.FirstOrDefault(reading =>
                        reading.ReadingDate >= current.ReadingDate.AddDays(-MileageHistoryDays) &&
                        reading.ReadingDate < current.ReadingDate &&
                        reading.OdometerReading < current.OdometerReading);
                    if (previous is not null)
                    {
                        var dailyAverage = (current.OdometerReading - previous.OdometerReading) /
                            (current.ReadingDate - previous.ReadingDate).TotalDays;
                        mileageDue = MileageDueDate(current.ReadingDate, distance, dailyAverage);
                    }
                    else
                    {
                        reasons.Add($"Mileage estimate uses {dailyKm} km/day because recent readings are limited.");
                        mileageDue = MileageDueDate(current.ReadingDate, distance, dailyKm);
                    }
                }
                else
                {
                    mileageDue = current.ReadingDate.Date;
                }

                if (distance == 0)
                    reasons.Add("Service mileage reached.");
                else if (distance <= 1_000)
                    reasons.Add("Service due within 1,000 km.");
                else if (distance <= 3_000)
                    reasons.Add("Approaching service mileage.");
            }

            var due = calendarDue is null ? mileageDue :
                mileageDue is null || calendarDue <= mileageDue ? calendarDue : mileageDue;
            if (due is null && remainingKm is null)
                reasons.Insert(0, "Insufficient data for a service estimate.");

            decimal? risk = due is null && remainingKm is null ? null :
                Math.Max(
                    remainingKm is { } km ? RiskFromDistance(km) : 0,
                    due is { } dueDate ? RiskFromDistance((dueDate.Date - capturedAt.Date).TotalDays * DefaultDailyKm) : 0);

            var breakdowns = vehicle.VehicleBreakdowns.Count(breakdown =>
                breakdown.BreakdownDate >= capturedAt.AddMonths(-6) && breakdown.BreakdownDate <= capturedAt);
            if (breakdowns > 0)
            {
                risk = risk is { } score ? Math.Min(score + breakdowns * 10m, 100m) : null;
                reasons.Add($"{breakdowns} breakdown(s) occurred in the last 6 months.");
            }

            var reason = string.Join(Environment.NewLine, reasons);
            if (existing is null)
                await predictions.AddAsync(new MaintenancePrediction(vehicle.Id, due, risk, reason, remainingKm, "System", capturedAt));
            else
                existing.UpdatePrediction(due, risk, reason, remainingKm, "System", capturedAt);
        }

        await unitOfWork.SaveChangesAsync();
    }

    private static int? RemainingKm(
        Guid vehicleId, VehicleOdometerHistory? current, ServiceHistory? service,
        bool hasCalendarSchedule, List<string> reasons)
    {
        if (service is null)
        {
            reasons.Add("No service history available.");
            return null;
        }

        if (current is null)
        {
            reasons.Add("No odometer reading available.");
            return null;
        }

        if (service.NextServiceKm is { } target)
            return (int)Math.Clamp(target - current.OdometerReading, 0, int.MaxValue);

        if (hasCalendarSchedule)
            return null;

        var serviceReading = service.VehicleOdometerHistory;
        if (serviceReading is null || serviceReading.VehicleId != vehicleId ||
            serviceReading.ReadingDate > current.ReadingDate ||
            serviceReading.OdometerReading > current.OdometerReading)
        {
            reasons.Add("No valid odometer reading linked to the last service.");
            return null;
        }

        reasons.Add($"Using the default {DefaultServiceIntervalKm:N0} km service interval.");
        return (int)Math.Max(DefaultServiceIntervalKm - (current.OdometerReading - serviceReading.OdometerReading), 0);
    }

    private static DateTime? MileageDueDate(DateTime readingDate, int remainingKm, double dailyKm)
    {
        var days = Math.Ceiling(remainingKm / dailyKm);
        return days <= (DateTime.MaxValue.Date - readingDate.Date).TotalDays
            ? readingDate.Date.AddDays(days)
            : null;
    }

    private static decimal RiskFromDistance(double remainingKm) => remainingKm switch
    {
        <= 1_000 => 90,
        <= 3_000 => 70,
        <= 5_000 => 50,
        _ => 20
    };
}
