using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

public sealed class VehicleOdometerHistoryConfiguration
    : BaseEntityConfiguration<VehicleOdometerHistory>
{
    public override void Configure(
        EntityTypeBuilder<VehicleOdometerHistory> builder)
    {
        base.Configure(builder);
        builder.ToTable(table => table.HasTrigger("TR_VehicleOdometerHistories_MaintenanceInputs"));

        builder.Property(x => x.Remarks)
            .HasMaxLength(500);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.OdometerHistories)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x =>
            new
            {
                x.VehicleId,
                x.ReadingDate
            });
    }
}