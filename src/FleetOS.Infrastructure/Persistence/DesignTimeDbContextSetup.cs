using FleetOS.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FleetOS.Infrastructure.Persistence;

public sealed class FleetDbContextDesignTimeSetup : IDesignTimeDbContextFactory<FleetDbContext>
{
    public FleetDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<FleetDbContext>()
            .UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection"))
            .Options);
}

public sealed class FleetIdentityDbContextDesignTimeSetup : IDesignTimeDbContextFactory<FleetIdentityDbContext>
{
    public FleetIdentityDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<FleetIdentityDbContext>()
            .UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection"), sql =>
                sql.MigrationsHistoryTable(FleetIdentityDbContext.MigrationsTable, FleetIdentityDbContext.Schema))
            .Options);
}
