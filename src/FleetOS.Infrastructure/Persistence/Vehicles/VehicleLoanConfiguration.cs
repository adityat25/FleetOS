using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

public sealed class VehicleLoanConfiguration
: BaseEntityConfiguration<VehicleLoan>
{
    public override void Configure(
        EntityTypeBuilder<VehicleLoan> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.LoanProvider)
            .HasMaxLength(250);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.VehicleLoans)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
