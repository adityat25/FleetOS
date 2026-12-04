using FleetOS.Domain.Entities.Billings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Billing
{
    public sealed class PaymentAllocationConfiguration
    : BaseEntityConfiguration<PaymentAllocation>
    {
        public override void Configure(
            EntityTypeBuilder<PaymentAllocation> builder)
        {
            base.Configure(builder);

            builder.HasOne(x => x.Payment)
                .WithMany(x => x.Allocations)
                .HasForeignKey(x => x.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Invoice)
                .WithMany(x => x.PaymentAllocations)
                .HasForeignKey(x => x.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x =>
                new
                {
                    x.PaymentId,
                    x.InvoiceId
                })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        }
    }
}
