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

        recurringJobManager.AddOrUpdate<
            ExpenseForecastJob>(
                "expense-forecast",
                x => x.ExecuteAsync(),
                Cron.Weekly);
    }
}