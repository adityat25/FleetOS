using FleetOS.Domain.Entities.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Analytics;

public class DriverScoreConfiguration
    : IEntityTypeConfiguration<DriverScore>
{
    public void Configure(
        EntityTypeBuilder<DriverScore> builder)
    {

        builder.HasKey(x => x.Id);

        builder.Property(x =>
                x.TripsCompleted)
            .IsRequired();

        builder.Property(x =>
                x.RevenueGenerated)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.FuelEfficiency)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.EfficiencyScore)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.CalculatedAt)
            .IsRequired();

        builder.HasIndex(x =>
            new
            {
                x.DriverId,
                x.CalculatedAt
            });

        builder.HasOne(x => x.Driver)
     .WithMany(x => x.DriverScores)
     .HasForeignKey(x => x.DriverId)
     .OnDelete(DeleteBehavior.Restrict);
    }
}