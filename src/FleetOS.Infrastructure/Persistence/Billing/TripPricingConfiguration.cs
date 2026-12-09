using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Shared;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Billing;

internal sealed class CustomerRateAgreementConfiguration : BaseEntityConfiguration<CustomerRateAgreement>
{
    public override void Configure(EntityTypeBuilder<CustomerRateAgreement> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
        builder.Property(x => x.Rate).HasPrecision(18, 2);
        builder.Property(x => x.SourceReference).HasMaxLength(300);
        builder.Property(x => x.IsActive).IsConcurrencyToken();
        builder.HasIndex(x => new { x.CustomerId, x.VehicleTypeId, x.RouteId, x.EffectiveFrom });
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Route>().WithMany().HasForeignKey(x => x.RouteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VehicleType>().WithMany().HasForeignKey(x => x.VehicleTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_CustomerRates_PositiveRate", "[Rate] > 0");
            table.HasCheckConstraint("CK_CustomerRates_EffectiveRange", "[EffectiveUntil] IS NULL OR [EffectiveUntil] > [EffectiveFrom]");
        });
    }
}

internal sealed class TripPricingSnapshotConfiguration : IEntityTypeConfiguration<TripPricingSnapshot>
{
    public void Configure(EntityTypeBuilder<TripPricingSnapshot> builder)
    {
        builder.HasKey(x => x.TripId);
        builder.Property(x => x.TripId).ValueGeneratedNever();
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
        builder.Property(x => x.BookedFreight).HasPrecision(18, 2);
        builder.Property(x => x.SourceReference).HasMaxLength(300);
        builder.HasOne<Trip>().WithOne().HasForeignKey<TripPricingSnapshot>(x => x.TripId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CustomerRateAgreement>().WithMany().HasForeignKey(x => x.AgreementId).OnDelete(DeleteBehavior.Restrict);
    }
}
