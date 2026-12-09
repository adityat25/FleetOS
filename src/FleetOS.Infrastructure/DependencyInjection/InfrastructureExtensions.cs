using FleetOS.Application.Features.Analytics.Interfaces;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Features.Customers.Interfaces;
using FleetOS.Application.Features.Dashboard.Interfaces;
using FleetOS.Application.Features.Drivers.Interfaces;
using FleetOS.Application.Features.Shared.Interfaces;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Repositories;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Repositories;
using FleetOS.Infrastructure.Services;
using FleetOS.Infrastructure.Services.Analytics;
using FleetOS.Infrastructure.Services.Billings;
using FleetOS.Infrastructure.Services.Customers;
using FleetOS.Infrastructure.Services.Dashboard;
using FleetOS.Infrastructure.Services.Drivers;
using FleetOS.Infrastructure.Services.Shared;
using FleetOS.Infrastructure.Services.Trips;
using FleetOS.Infrastructure.Services.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FleetOS.Infrastructure.DependencyInjection;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<FleetDbContext>(options =>
        {
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<FleetDbContext>());
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<IVehicleTripComparison, VehicleTripComparison>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IDriverAssignmentRepository, DriverAssignmentRepository>();
        services.AddScoped<IDriverDocumentRepository, DriverDocumentRepository>();
        services.AddScoped<IEMIInstallmentRepository, EMIInstallmentRepository>();
        services.AddScoped<IFuelEntryRepository, FuelEntryRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IPaymentAllocationRepository, PaymentAllocationRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IServiceHistoryRepository, ServiceHistoryRepository>();
        services.AddScoped<ITripExpenseRepository, TripExpenseRepository>();
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<IVehicleBreakdownRepository, VehicleBreakdownRepository>();
        services.AddScoped<IVehicleDocumentRepository, VehicleDocumentRepository>();
        services.AddScoped<IVehicleLoanRepository, VehicleLoanRepository>();
        services.AddScoped<IVehicleOdometerHistoryRepository, VehicleOdometerHistoryRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();

        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IVehicleService, VehicleService>();
        services.AddSingleton<FleetCalendar>();
        services.AddScoped<IMaintenanceScheduleService, MaintenanceScheduleService>();
        services.AddScoped<IVehicleCrewService, VehicleCrewService>();
        services.AddScoped<IVehicleCrewDirectory, VehicleCrewDirectory>();
        services.AddScoped<IVehicleDocumentService, VehicleDocumentService>();
        services.AddScoped<IVehicleLoanService, VehicleLoanService>();
        services.AddScoped<IVehicleOdometerService, VehicleOdometerService>();
        services.AddScoped<IVehicleBreakdownService, VehicleBreakdownService>();

        services.AddScoped<IDriverService, DriverService>();
        services.AddScoped<IDriverDocumentService, DriverDocumentService>();
        services.AddScoped<IDriverAssignmentService, DriverAssignmentService>();

        services.AddScoped<IRouteService, RouteService>();
        services.AddScoped<ITripService, TripService>();
        services.AddScoped<ITripExpenseService, TripExpenseService>();
        services.AddScoped<IFuelEntryService, FuelEntryService>();
        services.AddScoped<IServiceHistoryService, ServiceHistoryService>();

        services.AddScoped<ICustomerService, CustomerService>();

        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<TripPricingService>();
        services.AddScoped<ITripPricingService>(provider => provider.GetRequiredService<TripPricingService>());
        services.AddScoped<IReceivablesService, ReceivablesService>();
        services.AddScoped<IInvoiceAdjustmentService, InvoiceAdjustmentService>();
        services.AddScoped<IFleetCashForecastService, FleetCashForecastService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IPaymentAllocationService, PaymentAllocationService>();
        services.AddScoped<IEMIInstallmentService, EMIInstallmentService>();
        return services;
    }
}
