using FleetOS.Domain.Entities.Billings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Billing;

internal sealed class InvoiceAdjustmentConfiguration : IEntityTypeConfiguration<InvoiceAdjustment>
{
    public void Configure(EntityTypeBuilder<InvoiceAdjustment> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.Property(x => x.Kind).HasMaxLength(12);
        builder.Property(x => x.State).HasMaxLength(12);
        builder.Property(x => x.Reason).HasMaxLength(600);
        builder.Property(x => x.EvidenceReference).HasMaxLength(350);
        builder.Property(x => x.ReviewNote).HasMaxLength(600);
        builder.Property(x => x.RequestedBy).HasMaxLength(200);
        builder.Property(x => x.ReviewedBy).HasMaxLength(200);
        builder.Property(x => x.PostedBy).HasMaxLength(200);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.BeforeTotal).HasPrecision(18, 2);
        builder.Property(x => x.BeforeAllocated).HasPrecision(18, 2);
        builder.Property(x => x.AfterTotal).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.State, x.RequestedAt });
        builder.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("CK_InvoiceAdjustments_PositiveAmount", "[Amount] > 0"));
    }
}
