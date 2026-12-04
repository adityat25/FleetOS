using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Drivers
{
    public sealed class DriverAssignmentConfiguration
    : BaseEntityConfiguration<DriverAssignment>
    {
        public override void Configure(
            EntityTypeBuilder<DriverAssignment> builder)
        {
            base.Configure(builder);

            builder.HasOne(x => x.Driver)
                .WithMany(x => x.DriverAssignments)
                .HasForeignKey(x => x.DriverId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Vehicle)
                .WithMany(x => x.DriverAssignments)
                .HasForeignKey(x => x.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.DriverId)
                .IsUnique()
                .HasFilter("[IsCurrent] = 1 AND [IsDeleted] = 0");

            builder.HasIndex(x => x.VehicleId)
                .IsUnique()
                .HasFilter("[IsCurrent] = 1 AND [IsDeleted] = 0");
        }
    }
}
