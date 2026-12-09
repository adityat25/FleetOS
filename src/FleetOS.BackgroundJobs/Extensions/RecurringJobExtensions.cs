using FleetOS.BackgroundJobs.Jobs;
using Hangfire;

namespace FleetOS.BackgroundJobs.Extensions;

public static class RecurringJobExtensions
{
    public static void RegisterRecurringJobs(
        this WebApplication app)
    {
        var recurringJobManager =
            app.Services.GetRequiredService<
                IRecurringJobManager>();

        recurringJobManager.AddOrUpdate<
            FuelAnalyticsJob>(
                "fuel-analytics",
                x => x.ExecuteAsync(),
                Cron.Daily);

        recurringJobManager.AddOrUpdate<
            DriverScoreJob>(
                "driver-score",
                x => x.ExecuteAsync(),
                Cron.Daily);

        recurringJobManager.AddOrUpdate<
            MaintenancePredictionJob>(
                "maintenance-prediction",
                x => x.ExecuteAsync(),
                Cron.Daily);

        recurringJobManager.AddOrUpdate<VehicleServiceScheduleJob>(
            "vehicle-service-schedule-daily",
            job => job.ExecuteAsync(false, CancellationToken.None),
            Cron.Daily);
        recurringJobManager.AddOrUpdate<VehicleServiceScheduleJob>(
            "vehicle-service-schedule-pending",
            job => job.ExecuteAsync(true, CancellationToken.None),
            Cron.Minutely);

        recurringJobManager.AddOrUpdate<
            ExpenseForecastJob>(
                "expense-forecast",
                x => x.ExecuteAsync(),
                Cron.Weekly);
    }
}