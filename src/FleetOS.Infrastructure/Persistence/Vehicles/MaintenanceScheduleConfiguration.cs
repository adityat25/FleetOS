using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

internal sealed class VehicleTypeConfiguration : IEntityTypeConfiguration<VehicleType>
{
    public void Configure(EntityTypeBuilder<VehicleType> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Code).HasMaxLength(30);
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasData(
            new { Id = 1, Code = "TRUCK", Name = "Truck", IsActive = true },
            new { Id = 2, Code = "VAN", Name = "Van", IsActive = true },
            new { Id = 3, Code = "PICKUP", Name = "Pickup", IsActive = true },
            new { Id = 4, Code = "CAR", Name = "Car", IsActive = true },
            new { Id = 5, Code = "BUS", Name = "Bus", IsActive = true },
            new { Id = 6, Code = "TRAILER", Name = "Trailer", IsActive = true },
            new { Id = 7, Code = "CONTAINER", Name = "Container", IsActive = true });
    }
}

internal sealed class VehicleMaintenanceTemplateConfiguration : BaseEntityConfiguration<VehicleMaintenanceTemplate>
{
    public override void Configure(EntityTypeBuilder<VehicleMaintenanceTemplate> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.Manufacturer).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.EngineVariant).HasMaxLength(100);
        builder.Property(x => x.OperatingProfile).HasMaxLength(100);
        builder.Property(x => x.SourceReference).HasMaxLength(500);
        builder.Property(x => x.ApplicabilityKey).HasMaxLength(64).IsUnicode(false);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => new { x.ApplicabilityKey, x.Version }).IsUnique();
        builder.HasOne<VehicleType>().WithMany().HasForeignKey(x => x.VehicleTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("CK_MaintenanceTemplates_Years",
            "[ModelYearFrom] IS NULL OR [ModelYearTo] IS NULL OR [ModelYearFrom] <= [ModelYearTo]"));
    }
}

internal sealed class VehicleMaintenanceTemplateItemConfiguration : IEntityTypeConfiguration<VehicleMaintenanceTemplateItem>
{
    public void Configure(EntityTypeBuilder<VehicleMaintenanceTemplateItem> builder)
    {
        builder.HasKey(x => new { x.TemplateId, x.ServiceType });
        builder.HasOne<VehicleMaintenanceTemplate>().WithMany(x => x.Items)
            .HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        builder.ToTable(table => table.HasCheckConstraint("CK_MaintenanceTemplateItems_Interval",
            MaintenanceConstraints.Intervals));
    }
}

internal sealed class VehicleMaintenanceOverrideConfiguration : BaseEntityConfiguration<VehicleMaintenanceOverride>
{
    public override void Configure(EntityTypeBuilder<VehicleMaintenanceOverride> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.VehicleId, x.ServiceType }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.ToTable(table => table.HasCheckConstraint("CK_MaintenanceOverrides_Interval",
            MaintenanceConstraints.Intervals));
    }
}

internal sealed class VehicleServicePredictionConfiguration : IEntityTypeConfiguration<VehicleServicePrediction>
{
    public void Configure(EntityTypeBuilder<VehicleServicePrediction> builder)
    {
        builder.HasKey(x => new { x.VehicleId, x.ServiceType });
        builder.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Vehicle.IsDeleted);
        builder.Property(x => x.OdometerSource).HasMaxLength(20);
        builder.Property(x => x.DateSource).HasMaxLength(20);
        builder.Property(x => x.Reason).HasMaxLength(1000);
    }
}

internal static class MaintenanceConstraints
{
    public const string Intervals = "([IntervalKm] IS NULL OR [IntervalKm] > 0) AND " +
        "([IntervalMonths] IS NULL OR [IntervalMonths] > 0) AND " +
        "([IntervalKm] IS NOT NULL OR [IntervalMonths] IS NOT NULL)";
}
