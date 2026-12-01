using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Trips;

internal sealed class TripVehicleAttachmentConfiguration : IEntityTypeConfiguration<TripVehicleAttachment>
{
    public void Configure(EntityTypeBuilder<TripVehicleAttachment> builder)
    {
        builder.ToTable("TripVehicleAttachments");
        builder.HasKey(attachment => new { attachment.TripId, attachment.VehicleId });
        builder.HasOne<Trip>().WithMany(trip => trip.VehicleAttachments)
            .HasForeignKey(attachment => attachment.TripId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Vehicle>().WithMany()
            .HasForeignKey(attachment => attachment.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(attachment => attachment.VehicleNumber).HasMaxLength(50);
    }
}
