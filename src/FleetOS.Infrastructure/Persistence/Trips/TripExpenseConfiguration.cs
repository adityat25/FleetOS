using FleetOS.Domain.Entities.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trips;

public sealed class TripExpenseConfiguration
: BaseEntityConfiguration<TripExpense>
{
    public override void Configure(
        EntityTypeBuilder<TripExpense> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.ReceiptNumber)
            .HasMaxLength(100);

        builder.HasOne(x => x.Trip)
            .WithMany(x => x.TripExpenses)
            .HasForeignKey(x => x.TripId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
