using FleetOS.Domain.Entities.Trucks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trucks;

public sealed class TruckLoanConfiguration
: BaseEntityConfiguration<TruckLoan>
{
    public override void Configure(
        EntityTypeBuilder<TruckLoan> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.LoanProvider)
            .HasMaxLength(250);

        builder.HasOne(x => x.Truck)
            .WithMany(x => x.TruckLoans)
            .HasForeignKey(x => x.TruckId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
