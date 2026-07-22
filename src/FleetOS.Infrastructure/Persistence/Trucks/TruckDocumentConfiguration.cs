using FleetOS.Domain.Entities.Trucks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Trucks;

public sealed class TruckDocumentConfiguration
    : BaseEntityConfiguration<TruckDocument>
{
    public override void Configure(
        EntityTypeBuilder<TruckDocument> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.DocumentNumber)
            .HasMaxLength(100);

        builder.Property(x => x.DocumentFilePath)
            .HasMaxLength(1000);

        builder.HasOne(x => x.Truck)
            .WithMany(x => x.TruckDocuments)
            .HasForeignKey(x => x.TruckId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
