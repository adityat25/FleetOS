using FleetOS.Domain.Entities.Trucks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trucks;

public sealed class ServiceHistoryConfiguration
    : BaseEntityConfiguration<ServiceHistory>
{
    public override void Configure(
        EntityTypeBuilder<ServiceHistory> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.VendorName)
            .HasMaxLength(250);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.InvoiceNumber)
            .HasMaxLength(100);

        builder.HasOne(x => x.Truck)
            .WithMany(x => x.ServiceHistories)
            .HasForeignKey(x => x.TruckId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TruckOdometerHistory)
       .WithMany(x => x.ServiceHistories)
       .HasForeignKey(
            x => x.TruckOdometerHistoryId)
       .OnDelete(DeleteBehavior.Restrict);

    }
}