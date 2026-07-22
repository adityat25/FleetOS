using FleetOS.Domain.Entities;
using FleetOS.Domain.Entities.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOS.Infrastructure.Persistence.Customers
{
    public sealed class CustomerConfiguration
     : BaseEntityConfiguration<Customer>
    {
        public override void Configure(
            EntityTypeBuilder<Customer> builder)
        {
            base.Configure(builder);

            builder.Property(x => x.CustomerCode)
                .HasMaxLength(50)
                .IsRequired();

            builder.HasIndex(x => x.CustomerCode)
                .IsUnique();

            builder.HasIndex(x => x.GSTNumber)
                .IsUnique()
                .HasFilter("[GSTNumber] IS NOT NULL");

            builder.Property(x => x.CustomerName)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(x => x.Address)
                .HasMaxLength(500);
        }
    }
}
