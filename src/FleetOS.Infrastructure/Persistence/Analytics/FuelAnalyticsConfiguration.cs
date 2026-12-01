using FleetOS.Domain.Entities.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Analytics;

public class FuelAnalyticsConfiguration
    : IEntityTypeConfiguration<FuelAnalytics>
{
    public void Configure(
        EntityTypeBuilder<FuelAnalytics> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x =>
                x.TotalDistanceKm)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.ExpectedFuelConsumption)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.ActualFuelConsumption)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.Mileage)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.EfficiencyPercentage)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.CalculatedAt)
            .IsRequired();

        builder.HasIndex(x =>
            new
            {
                x.VehicleId,
                x.Year,
                x.Month
            })
            .IsUnique();

        builder.HasOne(x => x.Vehicle)
    .WithMany(x => x.FuelAnalytics)
    .HasForeignKey(x => x.VehicleId)
    .OnDelete(DeleteBehavior.Restrict);
    }
}