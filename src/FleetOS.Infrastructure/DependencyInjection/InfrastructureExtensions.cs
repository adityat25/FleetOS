using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Features.Customers.Interfaces;
using FleetOS.Application.Features.Drivers.Interfaces;
using FleetOS.Application.Features.Shared.Interfaces;
using FleetOS.Application.Features.Trips.Interfaces;
using FleetOS.Application.Features.Trucks.Interfaces;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Services;
using FleetOS.Infrastructure.Services.Billings;
using FleetOS.Infrastructure.Services.Customers;
using FleetOS.Infrastructure.Services.Drivers;
using FleetOS.Infrastructure.Services.Shared;
using FleetOS.Infrastructure.Services.Trips;
using FleetOS.Infrastructure.Services.Trucks;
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
        services.AddScoped<ITruckService, TruckService>();
        services.AddScoped<ITruckDocumentService, TruckDocumentService>();
        services.AddScoped<ITruckLoanService, TruckLoanService>();
        services.AddScoped<ITruckOdometerService, TruckOdometerService>();
        services.AddScoped<ITruckBreakdownService, TruckBreakdownService>();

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
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IPaymentAllocationService, PaymentAllocationService>();
        services.AddScoped<IEMIInstallmentService, EMIInstallmentService>();
        return services;
    }
}