using FleetOS.Domain.Entities.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trips;

public sealed class TripConfiguration
: BaseEntityConfiguration<Trip>
{
    public override void Configure(
        EntityTypeBuilder<Trip> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.TripStatus).IsConcurrencyToken();
        builder.Property(x => x.IsDeleted).IsConcurrencyToken();
        builder.Property(x => x.UpdatedAt).IsConcurrencyToken();
        builder.HasOne(x => x.Customer)
            .WithMany(x => x.Trips)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.Trips)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.Trips)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TripNumber)
       .IsUnique();

        builder.HasIndex(x => x.VehicleId);

        builder.HasIndex(x => x.DriverId);

        builder.HasIndex(x => x.CustomerId);


        builder.HasOne(x => x.Route)
            .WithMany(x => x.Trips)
            .HasForeignKey(x => x.RouteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.StartOdometerHistory)
            .WithMany()
            .HasForeignKey(x => x.StartOdometerHistoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EndOdometerHistory)
            .WithMany()
            .HasForeignKey(x => x.EndOdometerHistoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
