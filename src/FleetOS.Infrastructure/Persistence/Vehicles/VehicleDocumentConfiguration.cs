using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

public sealed class VehicleDocumentConfiguration
    : BaseEntityConfiguration<VehicleDocument>
{
    public override void Configure(
        EntityTypeBuilder<VehicleDocument> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.DocumentNumber)
            .HasMaxLength(100);

        builder.Property(x => x.DocumentFilePath)
            .HasMaxLength(1000);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.VehicleDocuments)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
