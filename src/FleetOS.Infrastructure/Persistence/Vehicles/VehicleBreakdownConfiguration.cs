using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

public sealed class VehicleBreakdownConfiguration
    : BaseEntityConfiguration<VehicleBreakdown>
{
    public override void Configure(
        EntityTypeBuilder<VehicleBreakdown> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Location)
            .HasMaxLength(300);

        builder.Property(x => x.Reason)
            .HasMaxLength(1000);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.VehicleBreakdowns)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Trip)
            .WithMany(x => x.VehicleBreakdowns)
            .HasForeignKey(x => x.TripId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}