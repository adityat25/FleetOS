using FleetOS.Application.Repositories;
using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Shared;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Infrastructure.Persistence.Extensions;
using Microsoft.Data.SqlClient;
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

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleCrewMember> VehicleCrewMembers => Set<VehicleCrewMember>();
    public DbSet<VehicleCrewPayRate> VehicleCrewPayRates => Set<VehicleCrewPayRate>();
    public DbSet<VehicleCrewDuty> VehicleCrewDuties => Set<VehicleCrewDuty>();
    public DbSet<TripCrewMember> TripCrewMembers => Set<TripCrewMember>();
    public DbSet<VehicleCrewAssignment> VehicleCrewAssignments => Set<VehicleCrewAssignment>();
    public DbSet<VehicleType> VehicleTypes => Set<VehicleType>();
    public DbSet<VehicleMaintenanceTemplate> VehicleMaintenanceTemplates => Set<VehicleMaintenanceTemplate>();
    public DbSet<VehicleMaintenanceTemplateItem> VehicleMaintenanceTemplateItems => Set<VehicleMaintenanceTemplateItem>();
    public DbSet<VehicleMaintenanceOverride> VehicleMaintenanceOverrides => Set<VehicleMaintenanceOverride>();
    public DbSet<VehicleServicePrediction> VehicleServicePredictions => Set<VehicleServicePrediction>();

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
    public DbSet<InvoiceAdjustment> InvoiceAdjustments => Set<InvoiceAdjustment>();
    public DbSet<CustomerRateAgreement> CustomerRateAgreements => Set<CustomerRateAgreement>();
    public DbSet<TripPricingSnapshot> TripPricingSnapshots => Set<TripPricingSnapshot>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();

    public DbSet<VehicleDocument> VehicleDocuments => Set<VehicleDocument>();
    public DbSet<VehicleLoan> VehicleLoans => Set<VehicleLoan>();
    public DbSet<VehicleBreakdown> VehicleBreakdowns => Set<VehicleBreakdown>();
    public DbSet<VehicleOdometerHistory> VehicleOdometerHistories => Set<VehicleOdometerHistory>();

    public DbSet<DriverDocument> DriverDocuments => Set<DriverDocument>();
    public DbSet<DriverAssignment> DriverAssignments => Set<DriverAssignment>();

    public DbSet<TripStatusHistory> TripStatusHistories => Set<TripStatusHistory>();
    public DbSet<DriverScore> DriverScores => Set<DriverScore>();

    public DbSet<FuelAnalytics> FuelAnalytics => Set<FuelAnalytics>();

    public DbSet<ExpenseForecast> ExpenseForecasts => Set<ExpenseForecast>();
    public DbSet<FleetCashForecastSnapshot> FleetCashForecastSnapshots => Set<FleetCashForecastSnapshot>();

    public DbSet<MaintenancePrediction> MaintenancePredictions =>
        Set<MaintenancePrediction>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        SaveWithRelationshipChecksAsync(acceptAllChangesOnSuccess, useAsync: false, CancellationToken.None)
            .GetAwaiter().GetResult();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        SaveWithRelationshipChecksAsync(acceptAllChangesOnSuccess, useAsync: true, cancellationToken);

    private async Task<int> SaveWithRelationshipChecksAsync(bool acceptAllChangesOnSuccess, bool useAsync, CancellationToken ct)
    {
        var checks = new RecordRelationshipChecks(this);
        if (!checks.Required)
            return await SaveCoreAsync(acceptAllChangesOnSuccess, useAsync, ct).ConfigureAwait(false);

        try
        {
            await using var transaction = Database.CurrentTransaction is not null ? null :
                useAsync ? await Database.BeginTransactionAsync(ct).ConfigureAwait(false) : Database.BeginTransaction();
            await checks.ValidateAsync(this, useAsync, ct).ConfigureAwait(false);
            var count = await SaveCoreAsync(transaction is null && acceptAllChangesOnSuccess, useAsync, ct).ConfigureAwait(false);
            if (transaction is not null)
            {
                if (useAsync)
                    await transaction.CommitAsync(ct).ConfigureAwait(false);
                else
                    transaction.Commit();
                if (acceptAllChangesOnSuccess)
                    ChangeTracker.AcceptAllChanges();
            }
            return count;
        }
        catch (Exception error) when (error is SqlException { Number: 1205 } ||
            error is DbUpdateException { InnerException: SqlException { Number: 1205 } })
        {
            throw new RecordRelationshipConflictException("A related record changed concurrently. Reload and try again.", error);
        }
    }

    private Task<int> SaveCoreAsync(bool acceptAllChanges, bool useAsync, CancellationToken ct) =>
        useAsync ? base.SaveChangesAsync(acceptAllChanges, ct) : Task.FromResult(base.SaveChanges(acceptAllChanges));

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(FleetDbContext).Assembly);
        modelBuilder.Entity<FleetCashForecastSnapshot>(snapshot =>
        {
            snapshot.Property(x => x.Id).ValueGeneratedNever();
            snapshot.Property(x => x.Scenario).HasMaxLength(20);
            snapshot.HasIndex(x => x.AsOf);
        });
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
