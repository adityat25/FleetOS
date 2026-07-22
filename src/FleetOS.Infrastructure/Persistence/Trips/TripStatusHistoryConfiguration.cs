using FleetOS.Domain.Entities.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trips
{
    public sealed class TripStatusHistoryConfiguration
    : BaseEntityConfiguration<TripStatusHistory>
    {
        public override void Configure(
            EntityTypeBuilder<TripStatusHistory> builder)
        {
            base.Configure(builder);

            builder.Property(x => x.Remarks)
                .HasMaxLength(500);

            builder.HasOne(x => x.Trip)
                .WithMany(x => x.StatusHistories)
                .HasForeignKey(x => x.TripId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
