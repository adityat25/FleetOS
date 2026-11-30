using FleetOS.Application.Repositories;
using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Shared;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Infrastructure.Persistence.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace FleetOS.Infrastructure.Persistence;

public class FleetDbContext : DbContext, IUnitOfWork
{
    public FleetDbContext(
        DbContextOptions<FleetDbContext> options)
        : base(options)
    {
    }

    public DbSet<Truck> Trucks => Set<Truck>();

    public DbSet<Driver> Drivers => Set<Driver>();

    public DbSet<Route> Routes => Set<Route>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<FuelEntry> FuelEntries => Set<FuelEntry>();

    public DbSet<TripExpense> TripExpenses => Set<TripExpense>();

    public DbSet<ServiceHistory> ServiceHistories => Set<ServiceHistory>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<EMIInstallment> EMIs => Set<EMIInstallment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();

    public DbSet<TruckDocument> TruckDocuments => Set<TruckDocument>();
    public DbSet<TruckLoan> TruckLoans => Set<TruckLoan>();
    public DbSet<TruckBreakdown> TruckBreakdowns => Set<TruckBreakdown>();
    public DbSet<TruckOdometerHistory> TruckOdometerHistories => Set<TruckOdometerHistory>();

    public DbSet<DriverDocument> DriverDocuments => Set<DriverDocument>();
    public DbSet<DriverAssignment> DriverAssignments => Set<DriverAssignment>();

    public DbSet<TripStatusHistory> TripStatusHistories => Set<TripStatusHistory>();
    public DbSet<DriverScore> DriverScores => Set<DriverScore>();

    public DbSet<FuelAnalytics> FuelAnalytics => Set<FuelAnalytics>();

    public DbSet<ExpenseForecast> ExpenseForecasts => Set<ExpenseForecast>();

    public DbSet<MaintenancePrediction> MaintenancePredictions =>
        Set<MaintenancePrediction>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(FleetDbContext).Assembly);
        modelBuilder.ApplyEnumConversions();
        ApplySoftDeleteQueryFilters(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
    private static void ApplySoftDeleteQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.FindProperty(nameof(BaseEntity<Guid>.IsDeleted))
                is not null)
            {
                var parameter =
                    Expression.Parameter(
                        entityType.ClrType,
                        "e");

                var body =
                    Expression.Equal(
                        Expression.Property(
                            parameter,
                            nameof(BaseEntity<Guid>.IsDeleted)),
                        Expression.Constant(false));

                var lambda =
                    Expression.Lambda(
                        body,
                        parameter);

                modelBuilder.Entity(entityType.ClrType)
                    .HasQueryFilter(lambda);
            }
        }
    }
}
