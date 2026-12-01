using FleetOS.Domain.Entities.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trips;

public sealed class FuelEntryConfiguration
    : BaseEntityConfiguration<FuelEntry>
{
    public override void Configure(
        EntityTypeBuilder<FuelEntry> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.ReferenceNumber)
            .HasMaxLength(100);

        builder.Property(x => x.FuelStationName)
            .HasMaxLength(250);

        builder.Property(x => x.FuelStationLocation)
            .HasMaxLength(500);

        builder.HasOne(x => x.Trip)
            .WithMany(x => x.FuelEntries)
            .HasForeignKey(x => x.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.FuelEntries)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.FuelEntries)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.VehicleOdometerHistory)
       .WithMany(x => x.FuelEntries)
       .HasForeignKey(
            x => x.VehicleOdometerHistoryId)
       .OnDelete(DeleteBehavior.Restrict);
    }
}
