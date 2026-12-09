using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

public sealed class ServiceHistoryConfiguration
    : BaseEntityConfiguration<ServiceHistory>
{
    public override void Configure(
        EntityTypeBuilder<ServiceHistory> builder)
    {
        base.Configure(builder);
        builder.ToTable(table => table.HasTrigger("TR_ServiceHistories_MaintenanceInputs"));

        builder.Property(x => x.VendorName)
            .HasMaxLength(250);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.InvoiceNumber)
            .HasMaxLength(100);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.ServiceHistories)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.VehicleOdometerHistory)
       .WithMany(x => x.ServiceHistories)
       .HasForeignKey(
            x => x.VehicleOdometerHistoryId)
       .OnDelete(DeleteBehavior.Restrict);

    }
}