using FleetOS.Domain.Entities.Trucks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trucks;

public sealed class TruckOdometerHistoryConfiguration
    : BaseEntityConfiguration<TruckOdometerHistory>
{
    public override void Configure(
        EntityTypeBuilder<TruckOdometerHistory> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Remarks)
            .HasMaxLength(500);

        builder.HasOne(x => x.Truck)
            .WithMany(x => x.OdometerHistories)
            .HasForeignKey(x => x.TruckId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x =>
            new
            {
                x.TruckId,
                x.ReadingDate
            });
    }
}