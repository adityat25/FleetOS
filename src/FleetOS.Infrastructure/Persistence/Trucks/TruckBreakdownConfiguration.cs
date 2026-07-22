using FleetOS.Domain.Entities.Trucks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trucks;

public sealed class TruckBreakdownConfiguration
    : BaseEntityConfiguration<TruckBreakdown>
{
    public override void Configure(
        EntityTypeBuilder<TruckBreakdown> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Location)
            .HasMaxLength(300);

        builder.Property(x => x.Reason)
            .HasMaxLength(1000);

        builder.HasOne(x => x.Truck)
            .WithMany(x => x.TruckBreakdowns)
            .HasForeignKey(x => x.TruckId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Trip)
            .WithMany(x => x.TruckBreakdowns)
            .HasForeignKey(x => x.TripId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}