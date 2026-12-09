using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

internal sealed class VehicleCrewDutyConfiguration : BaseEntityConfiguration<VehicleCrewDuty>
{
    public override void Configure(EntityTypeBuilder<VehicleCrewDuty> builder)
    {
        base.Configure(builder);
        builder.HasOne(x => x.CrewMember).WithMany().HasForeignKey(x => x.CrewMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VehicleCrewPayRate>().WithMany().HasForeignKey(x => x.PayRateId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.CrewMemberId, x.DutyOn }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.VehicleId, x.DutyOn });
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.IsDeleted).IsConcurrencyToken();
    }
}

internal sealed class TripCrewMemberConfiguration : BaseEntityConfiguration<TripCrewMember>
{
    public override void Configure(EntityTypeBuilder<TripCrewMember> builder)
    {
        base.Configure(builder);
        builder.HasOne<Trip>().WithMany().HasForeignKey(x => x.TripId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VehicleCrewMember>().WithMany().HasForeignKey(x => x.CrewMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TripId, x.CrewMemberId }).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(VehicleCrewMember.NameMaxLength);
        builder.Property(x => x.PerTripPay).HasPrecision(18, 2);
    }
}
