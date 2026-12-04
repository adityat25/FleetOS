using FleetOS.Domain.Entities.Billings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Billing;

public sealed class PaymentConfiguration
: BaseEntityConfiguration<Payment>
{
    public override void Configure(
        EntityTypeBuilder<Payment> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.UpdatedAt).IsConcurrencyToken();
        builder.Property(x => x.IsDeleted).IsConcurrencyToken();

        builder.HasIndex(x => x.PaymentNumber)
            .IsUnique();

        builder.HasOne(x => x.Customer)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.PaymentDate)
            .HasConversion(date => date.ToDateTime(TimeOnly.MinValue), value => DateOnly.FromDateTime(value))
            .HasColumnType("datetime2");

        builder.HasIndex(x => x.PaymentDate);

        builder.HasIndex(x => x.CustomerId);
    }
}
