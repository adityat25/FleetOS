using FleetOS.Domain.Entities.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Analytics;

public class ExpenseForecastConfiguration
    : IEntityTypeConfiguration<ExpenseForecast>
{
    public void Configure(
        EntityTypeBuilder<ExpenseForecast> builder)
    {

        builder.HasKey(x => x.Id);

        builder.Property(x =>
                x.PredictedExpense)
            .HasPrecision(18, 2);

        builder.Property(x =>
                x.ConfidenceScore)
            .HasPrecision(5, 2);

        builder.Property(x =>
                x.GeneratedAt)
            .IsRequired();

        builder.HasIndex(x =>
            new
            {
                x.VehicleId,
                x.ForecastYear,
                x.ForecastMonth
            })
            .IsUnique();

        builder.HasOne(x => x.Vehicle)
    .WithMany(x => x.ExpenseForecasts)
    .HasForeignKey(x => x.VehicleId)
    .OnDelete(DeleteBehavior.Restrict);
    }
}