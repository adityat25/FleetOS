using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Authentication;

public sealed class FleetIdentityDbContext(DbContextOptions<FleetIdentityDbContext> options)
    : IdentityDbContext<StaffUser, IdentityRole<Guid>, Guid>(options)
{
    public const string Schema = "auth";
    public const string MigrationsTable = "__IdentityMigrations";

    public DbSet<StaffSession> StaffSessions => Set<StaffSession>();
    public DbSet<StaffRoleAccess> StaffRoleAccess => Set<StaffRoleAccess>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema);

        builder.Entity<StaffUser>()
            .HasIndex(user => user.NormalizedEmail)
            .HasDatabaseName("EmailIndex")
            .IsUnique();

        builder.Entity<IdentityUserRole<Guid>>().HasIndex(role => role.UserId).IsUnique();

        builder.Entity<StaffSession>(session =>
        {
            session.ToTable("StaffSessions");
            session.Property(row => row.RefreshTokenHash).HasMaxLength(64).IsUnicode(false);
            session.Property(row => row.SecurityStamp).HasMaxLength(256);
            session.HasOne(row => row.StaffUser).WithMany().HasForeignKey(row => row.StaffUserId);
        });

        // Identity's claim stores operate on the owning user/role and claim values.
        // Use GUID database keys for claim rows as well as users and roles.
        builder.Entity<IdentityUserClaim<Guid>>(claim =>
        {
            claim.Property<Guid>("ClaimId").HasColumnName("Id").ValueGeneratedOnAdd();
            claim.HasKey("ClaimId");
            claim.Ignore(row => row.Id);
        });
        builder.Entity<IdentityRoleClaim<Guid>>(claim =>
        {
            claim.Property<Guid>("ClaimId").HasColumnName("Id").ValueGeneratedOnAdd();
            claim.HasKey("ClaimId");
            claim.Ignore(row => row.Id);
        });

        IdentityRole<Guid>[] roles = [
            Role("33161ca0-db27-4e43-b7e6-0991f5bb7c61", FleetRoles.SuperAdmin),
            Role("606d9008-1860-4bc3-9ab6-c5c45dfa9920", FleetRoles.Admin),
            Role("e7351b71-e2a3-48e2-a87a-b01b1c46d109", FleetRoles.Operations),
            Role("ea89b383-71fe-4705-93fb-b44c323b6508", FleetRoles.Finance),
            Role("a1b49403-e713-4eee-aadd-d6a956c592b2", FleetRoles.Viewer)];
        builder.Entity<IdentityRole<Guid>>().HasData(roles);

        builder.Entity<StaffRoleAccess>(access =>
        {
            access.ToTable("StaffRoleAccess");
            access.HasKey(row => row.RoleId);
            access.Property(row => row.Version).IsRowVersion();
            access.HasOne<IdentityRole<Guid>>().WithOne().HasForeignKey<StaffRoleAccess>(row => row.RoleId);
            access.HasData(roles.Where(role => role.Name != FleetRoles.SuperAdmin).Select(role => new
            {
                RoleId = role.Id,
                Grants = FleetPermissions.DefaultGrants(role.Name!)
            }));
        });
    }

    private static IdentityRole<Guid> Role(string id, string name) =>
        new() { Id = Guid.Parse(id), Name = name, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = id };
}
