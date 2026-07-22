using FleetOS.Domain.Entities.Trucks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trucks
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

            builder.HasOne(x => x.TruckLoan)
                .WithMany(x => x.EMIInstallments)
                .HasForeignKey(x => x.TruckLoanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x =>
                new
                {
                    x.TruckLoanId,
                    x.InstallmentNumber
                })
                .IsUnique();
        }
    }
}
