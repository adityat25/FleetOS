using FleetOS.Domain.Entities.Shared;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Infrastructure.Persistence.Shared;

public sealed class RouteConfiguration
: BaseEntityConfiguration<Route>
{
    public override void Configure(
        EntityTypeBuilder<Route> builder)
    {
        base.Configure(builder);

        builder.HasIndex(x => x.RouteCode)
            .IsUnique();

        builder.Property(x => x.RouteCode)
            .HasMaxLength(50);

        builder.Property(x => x.SourceLocation)
            .HasMaxLength(250);

        builder.Property(x => x.DestinationLocation)
            .HasMaxLength(250);
    }
}
