using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FleetOS.Infrastructure.Authentication;

public static class IdentityPersistenceExtensions
{
    public static IServiceCollection AddFleetIdentity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<FleetIdentityDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"), sql =>
                sql.MigrationsHistoryTable(FleetIdentityDbContext.MigrationsTable, FleetIdentityDbContext.Schema)));

        services.AddIdentity<StaffUser, IdentityRole<Guid>>(identity =>
            {
                identity.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
                identity.User.RequireUniqueEmail = true;
                identity.SignIn.RequireConfirmedEmail = true;
                identity.Password.RequiredLength = 12;
                identity.Lockout.MaxFailedAccessAttempts = 5;
                identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<FleetIdentityDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = TimeSpan.FromHours(24));
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.Zero);

        services.AddScoped<StaffAccounts>();
        services.AddScoped<StaffRolePermissions>();
        return services;
    }
}
