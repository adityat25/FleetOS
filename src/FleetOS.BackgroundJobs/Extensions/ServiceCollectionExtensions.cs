using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.BackgroundJobs.Jobs;
using FleetOS.BackgroundJobs.Services;

namespace FleetOS.BackgroundJobs.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection
        AddFleetBackgroundJobs(
            this IServiceCollection services)
    {
        services.AddScoped<
            IFuelAnalyticsService,
            FuelAnalyticsService>();

        services.AddScoped<
            IDriverScoreService,
            DriverScoreService>();

        services.AddScoped<
            IMaintenancePredictionService,
            MaintenancePredictionService>();

        services.AddScoped<
            IExpenseForecastService,
            ExpenseForecastService>();

        services.AddScoped<
            FuelAnalyticsJob>();

        services.AddScoped<
            DriverScoreJob>();

        services.AddScoped<
            MaintenancePredictionJob>();

        services.AddScoped<
            ExpenseForecastJob>();

        return services;
    }
}