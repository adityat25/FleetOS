using FleetOS.Domain.Entities.Drivers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Drivers;

public sealed class DriverDocumentConfiguration
 : BaseEntityConfiguration<DriverDocument>
{
    public override void Configure(
        EntityTypeBuilder<DriverDocument> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.DocumentNumber)
            .HasMaxLength(100);

        builder.Property(x => x.DocumentPath)
            .HasMaxLength(1000);

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.DriverDocuments)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
