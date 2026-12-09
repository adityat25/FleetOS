using FleetOS.Domain.Entities.Billings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Billing;

public sealed class InvoiceConfiguration
: BaseEntityConfiguration<Invoice>
{
    public override void Configure(
        EntityTypeBuilder<Invoice> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.UpdatedAt).IsConcurrencyToken();
        builder.Property(x => x.PostedAdjustmentTotal).HasPrecision(18, 2);
        builder.Property(x => x.IsDeleted).IsConcurrencyToken();

        builder.HasIndex(x => x.InvoiceNumber)
            .IsUnique();

        builder.HasIndex(x => x.TripId)
            .IsUnique();

        builder.HasOne(x => x.Customer)
            .WithMany(x => x.Invoices)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Trip)
            .WithOne(x => x.Invoice)
            .HasForeignKey<Invoice>(x => x.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.InvoiceDate);

        builder.HasIndex(x => x.CustomerId);
    }
}
