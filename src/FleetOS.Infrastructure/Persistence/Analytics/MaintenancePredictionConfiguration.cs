using FleetOS.Domain.Entities.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Analytics;

public class MaintenancePredictionConfiguration
    : IEntityTypeConfiguration<MaintenancePrediction>
{
    public void Configure(
        EntityTypeBuilder<MaintenancePrediction> builder)
    {

        builder.HasKey(x => x.Id);

        builder.Property(x =>
                x.RiskScore)
            .HasPrecision(5, 2);

        builder.Property(x =>
                x.EstimatedRemainingKm)
            .IsRequired();

        builder.Property(x =>
                x.PredictionReason)
            .HasMaxLength(500);

        builder.Property(x =>
                x.GeneratedAt)
            .IsRequired();

        builder.Property(x =>
                x.PredictedServiceDate)
            .IsRequired();

        builder.HasIndex(x =>
            new
            {
                x.VehicleId,
                x.GeneratedAt
            });

        builder.HasOne(x => x.Vehicle)
    .WithMany(x => x.MaintenancePredictions)
    .HasForeignKey(x => x.VehicleId)
    .OnDelete(DeleteBehavior.Restrict);
    }
}