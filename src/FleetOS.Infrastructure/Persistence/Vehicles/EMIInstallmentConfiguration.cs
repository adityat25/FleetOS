using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Vehicles
{
    public sealed class EMIInstallmentConfiguration
    : BaseEntityConfiguration<EMIInstallment>
    {
        public override void Configure(
            EntityTypeBuilder<EMIInstallment> builder)
        {
            base.Configure(builder);

            builder.Property(x => x.PaymentReferenceNo)
                .HasMaxLength(100);

            builder.HasOne(x => x.VehicleLoan)
                .WithMany(x => x.EMIInstallments)
                .HasForeignKey(x => x.VehicleLoanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x =>
                new
                {
                    x.VehicleLoanId,
                    x.InstallmentNumber
                })
                .IsUnique();
        }
    }
}
