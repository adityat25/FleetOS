using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

public sealed class VehicleConfiguration
    : BaseEntityConfiguration<Vehicle>
{
    public override void Configure(
        EntityTypeBuilder<Vehicle> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.VehicleType)
            .HasDefaultValue(VehicleTypeEnum.Truck, "DF_Vehicles_VehicleType")
            .IsConcurrencyToken();
        builder.HasOne<VehicleType>().WithMany().HasForeignKey(x => x.VehicleTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VehicleMaintenanceTemplate>().WithMany().HasForeignKey(x => x.MaintenanceTemplateId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.EngineVariant).HasMaxLength(100);
        builder.Property(x => x.OperatingProfile).HasMaxLength(100);
        builder.Property(x => x.MaintenanceConfigurationRevision).IsConcurrencyToken();
        builder.Property(x => x.MaintenanceInputVersion).HasDefaultValueSql("NEWID()");
        builder.Property(x => x.Manufacturer).IsConcurrencyToken();
        builder.Property(x => x.Model).IsConcurrencyToken();
        builder.Property(x => x.ManufacturingYear).IsConcurrencyToken();
        builder.Property(x => x.VehicleStatus).IsConcurrencyToken();
        builder.Property(x => x.IsDeleted).IsConcurrencyToken();
        builder.HasIndex(x => x.VehicleNumber).IsUnique();
        builder.HasIndex(x => x.RegistrationNumber).IsUnique();
        builder.HasIndex(x => x.ChassisNumber).IsUnique();
        builder.HasIndex(x => x.EngineNumber).IsUnique();

        builder.Property(x => x.VehicleNumber)
            .HasMaxLength(50);

        builder.Property(x => x.RegistrationNumber)
            .HasMaxLength(50);

        builder.Property(x => x.ChassisNumber)
            .HasMaxLength(100);

        builder.Property(x => x.EngineNumber)
            .HasMaxLength(100);

        builder.Property(x => x.Manufacturer)
            .HasMaxLength(100);

        builder.Property(x => x.Model)
            .HasMaxLength(100);
    }
}
