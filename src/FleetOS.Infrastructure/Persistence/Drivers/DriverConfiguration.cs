using FleetOS.Domain.Entities.Drivers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Drivers;

public sealed class DriverConfiguration
    : BaseEntityConfiguration<Driver>
{
    public override void Configure(
        EntityTypeBuilder<Driver> builder)
    {
        base.Configure(builder);
        builder.Property(driver => driver.DriverStatus).IsConcurrencyToken();
        builder.Property(driver => driver.IsDeleted).IsConcurrencyToken();

        builder.HasIndex(x => x.DriverCode)
            .IsUnique();

        builder.Property(x => x.DriverCode)
            .HasMaxLength(50);

        builder.Property(x => x.DriverName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(20);

        builder.Property(x => x.AlternatePhoneNumber)
            .HasMaxLength(20);

        builder.Property(x => x.Address)
            .HasMaxLength(500);

        builder.Property(x => x.EmergencyContactName)
            .HasMaxLength(200);

        builder.Property(x => x.EmergencyContactNumber)
            .HasMaxLength(20);
    }
}
