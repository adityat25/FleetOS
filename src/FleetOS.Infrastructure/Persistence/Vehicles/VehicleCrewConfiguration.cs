using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

internal sealed class VehicleCrewMemberConfiguration : BaseEntityConfiguration<VehicleCrewMember>
{
    public override void Configure(EntityTypeBuilder<VehicleCrewMember> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.Name).HasMaxLength(VehicleCrewMember.NameMaxLength);
        builder.Property(x => x.UpdatedAt).IsConcurrencyToken();
        builder.ToTable(table => table.HasCheckConstraint("CK_VehicleCrewMembers_DefaultRole",
            "[DefaultRole] IN (N'Conductor', N'Cleaner')"));
    }
}

internal sealed class VehicleCrewPayRateConfiguration : BaseEntityConfiguration<VehicleCrewPayRate>
{
    public override void Configure(EntityTypeBuilder<VehicleCrewPayRate> builder)
    {
        base.Configure(builder);
        builder.HasOne<VehicleCrewMember>().WithMany().HasForeignKey(x => x.CrewMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.CrewMemberId, x.EffectiveFrom }).IsUnique();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_VehicleCrewPayRates_Basis", "[PayBasis] IN (N'Daily', N'PerTrip', N'Monthly')");
            table.HasCheckConstraint("CK_VehicleCrewPayRates_Amount", "[Amount] >= 0");
        });
    }
}

internal sealed class VehicleCrewAssignmentConfiguration : BaseEntityConfiguration<VehicleCrewAssignment>
{
    public override void Configure(EntityTypeBuilder<VehicleCrewAssignment> builder)
    {
        base.Configure(builder);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CrewMember).WithMany().HasForeignKey(x => x.CrewMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.CrewMemberId, x.AssignedOn });
        builder.HasIndex(x => x.CrewMemberId).IsUnique().HasFilter("[ReleasedOn] IS NULL AND [IsDeleted] = 0");
        builder.Property(x => x.ReleasedOn).IsConcurrencyToken();
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_VehicleCrewAssignments_Role", "[Role] IN (N'Conductor', N'Cleaner')");
            table.HasCheckConstraint("CK_VehicleCrewAssignments_Dates", "[ReleasedOn] IS NULL OR [ReleasedOn] >= [AssignedOn]");
        });
    }
}
