using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Infrastructure.Services.Vehicles;

internal static class VehicleServiceCalculation
{
    private const int MileageHistoryDays = 90;

    public static IEnumerable<VehicleServicePrediction> Calculate(Vehicle vehicle,
        IReadOnlyList<ServiceHistory> services, IReadOnlyList<VehicleOdometerHistory> readings,
        IReadOnlyList<VehicleMaintenanceTemplateItem> items, IReadOnlyList<VehicleMaintenanceOverride> overrides,
        DateTime capturedAt, FleetCalendar calendar)
    {
        var current = readings.FirstOrDefault();
        var today = calendar.LocalDate(capturedAt);
        var serviceTypes = items.Select(x => x.ServiceType).Union(overrides.Select(x => x.ServiceType))
            .Union(services.Where(x => x.NextServiceKm.HasValue || x.NextServiceDate.HasValue).Select(x => x.ServiceType));

        foreach (var type in serviceTypes)
        {
            var service = services.FirstOrDefault(x => x.ServiceType == type);
            var item = items.FirstOrDefault(x => x.ServiceType == type);
            var custom = overrides.FirstOrDefault(x => x.ServiceType == type);
            var km = custom?.IntervalKm ?? item?.IntervalKm;
            var months = custom?.IntervalMonths ?? item?.IntervalMonths;
            var row = new VehicleServicePrediction
            {
                VehicleId = vehicle.Id,
                ServiceType = type,
                InputVersion = vehicle.MaintenanceInputVersion,
                CalculatedAt = capturedAt,
                ServiceHistoryId = service?.Id,
                TemplateId = item?.TemplateId,
                OverrideId = custom?.Id,
                TargetOdometerKm = service?.NextServiceKm,
                ScheduledDate = service?.NextServiceDate,
                OdometerSource = service?.NextServiceKm is not null ? "Workshop" : null,
                DateSource = service?.NextServiceDate is not null ? "Workshop" : null
            };
            var issues = new List<string>();
            if (row.ScheduledDate is null && months is { } intervalMonths)
            {
                if (service is null)
                    issues.Add("No completed service date for the calendar interval.");
                else
                {
                    row.ScheduledDate = AddMonths(calendar.LocalDate(service.ServiceDate), intervalMonths);
                    row.DateSource = row.ScheduledDate is null ? null : custom?.IntervalMonths is null ? "Template" : "Override";
                    if (row.ScheduledDate is null)
                        issues.Add("Calendar interval exceeds the supported date range.");
                }
            }

            if (row.TargetOdometerKm is null && km is { } intervalKm)
            {
                var baseline = service?.VehicleOdometerHistory;
                if (baseline is null || baseline.VehicleId != vehicle.Id ||
                    baseline.OdometerReading <= 0 || baseline.ReadingDate > service!.ServiceDate ||
                    baseline.OdometerReading > long.MaxValue - intervalKm ||
                    (current is not null && (baseline.OdometerReading > current.OdometerReading ||
                        IsDiscontinuous(readings.Where(r => r.ReadingDate >= baseline.ReadingDate)))))
                    issues.Add("No valid odometer baseline linked to the last service.");
                else
                {
                    row.TargetOdometerKm = baseline.OdometerReading + intervalKm;
                    row.OdometerSource = custom?.IntervalKm is null ? "Template" : "Override";
                }
            }

            row.IsIncomplete = issues.Count > 0;
            if (row.TargetOdometerKm is { } target)
            {
                if (current is null)
                {
                    issues.Add("No current odometer reading.");
                    row.IsIncomplete = true;
                }
                else if (service?.VehicleOdometerHistory is { } workshopReading &&
                    row.OdometerSource == "Workshop" && target < workshopReading.OdometerReading)
                {
                    issues.Add("Workshop target is below the service odometer and requires review.");
                    row.IsIncomplete = true;
                }
                else
                {
                    row.RemainingKm = Math.Max(target - current.OdometerReading, 0);
                    if (row.RemainingKm > 0)
                    {
                        row.ProjectedMileageDate = ProjectMileage(readings, current, today, row.RemainingKm.Value, calendar);
                        if (row.ProjectedMileageDate is null)
                        {
                            issues.Add("Insufficient recent odometer history for a mileage projection.");
                            row.IsIncomplete = true;
                        }
                    }
                }
            }
            if (row.ScheduledDate is null && row.TargetOdometerKm is null && issues.Count == 0)
            {
                issues.Add("No interval or current workshop target is recorded.");
                row.IsIncomplete = true;
            }

            row.Reason = string.Join(" ", issues);
            yield return row;
        }
    }

    // Use at least two distinct readings at least one day apart, both within 90 days.
    // A decrease in the observed window requires review before projecting.
    private static DateOnly? ProjectMileage(IReadOnlyList<VehicleOdometerHistory> readings,
        VehicleOdometerHistory current, DateOnly today, long remainingKm, FleetCalendar calendar)
    {
        var earliest = Math.Max(today.DayNumber - MileageHistoryDays, DateOnly.MinValue.DayNumber);
        var recent = readings.Where(r => calendar.LocalDate(r.ReadingDate).DayNumber >= earliest).ToArray();
        if (recent.Length < 2 || IsDiscontinuous(recent))
            return null;
        var previous = recent[^1];
        var days = (current.ReadingDate - previous.ReadingDate).TotalDays;
        var distance = current.OdometerReading - previous.OdometerReading;
        if (days < 1 || distance <= 0)
            return null;

        var readingDate = calendar.LocalDate(current.ReadingDate);
        var untilDue = Math.Ceiling(remainingKm * days / distance);
        return untilDue <= DateOnly.MaxValue.DayNumber - readingDate.DayNumber
            ? readingDate.AddDays((int)untilDue)
            : null;
    }

    private static bool IsDiscontinuous(IEnumerable<VehicleOdometerHistory> readings) =>
        readings.Zip(readings.Skip(1)).Any(pair =>
            pair.First.OdometerReading < pair.Second.OdometerReading ||
            (pair.First.ReadingDate == pair.Second.ReadingDate &&
                pair.First.OdometerReading != pair.Second.OdometerReading));

    private static DateOnly? AddMonths(DateOnly date, int months) =>
        months <= (9999 - date.Year) * 12 + 12 - date.Month ? date.AddMonths(months) : null;
}
