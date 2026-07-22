using FleetOS.Domain.Entities.Trucks;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trucks;

public sealed class TruckConfiguration
    : BaseEntityConfiguration<Truck>
{
    public override void Configure(
        EntityTypeBuilder<Truck> builder)
    {
        base.Configure(builder);

        builder.HasIndex(x => x.TruckNumber).IsUnique();
        builder.HasIndex(x => x.RegistrationNumber).IsUnique();
        builder.HasIndex(x => x.ChassisNumber).IsUnique();
        builder.HasIndex(x => x.EngineNumber).IsUnique();

        builder.Property(x => x.TruckNumber)
            .HasMaxLength(50);

        builder.Property(x => x.RegistrationNumber)
            .HasMaxLength(50);

        builder.Property(x => x.ChassisNumber)
            .HasMaxLength(100);

        builder.Property(x => x.EngineNumber)
            .HasMaxLength(100);

        builder.Property(x => x.Manufacturer)
            .HasMaxLength(100);

        builder.Property(x => x.Model)
            .HasMaxLength(100);
    }
}
