using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Authentication;

public sealed record StaffRoleProfile(Guid Id, string Name, string[] Permissions, string? Version);

public sealed class StaffRolePermissions(FleetIdentityDbContext db)
{
    public async Task<string[]> GetAsync(string role, CancellationToken cancellationToken)
    {
        var grants = role == FleetRoles.SuperAdmin
            ? RoleGrants.All
            : await (from access in db.StaffRoleAccess
                     join identityRole in db.Roles on access.RoleId equals identityRole.Id
                     where identityRole.Name == role
                     select access.Grants).SingleOrDefaultAsync(cancellationToken);
        return FleetPermissions.ForRole(role, grants);
    }

    public async Task<StaffRoleProfile[]> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await (from role in db.Roles.AsNoTracking()
                          join access in db.StaffRoleAccess.AsNoTracking() on role.Id equals access.RoleId into settings
                          from access in settings.DefaultIfEmpty()
                          select new { role.Id, role.Name, Access = access }).ToListAsync(cancellationToken);

        return FleetRoles.All.SelectMany(name => rows.Where(row => row.Name == name).Select(row =>
            new StaffRoleProfile(row.Id, name,
                FleetPermissions.ForRole(name, name == FleetRoles.SuperAdmin ? RoleGrants.All : row.Access?.Grants ?? RoleGrants.None),
                row.Access is null || name == FleetRoles.SuperAdmin ? null : Convert.ToBase64String(row.Access.Version))))
            .ToArray();
    }

    public async Task<IdentityResult> UpdateAsync(Guid roleId, IReadOnlyCollection<string> permissions,
        string version, CancellationToken cancellationToken)
    {
        var role = await db.Roles.FindAsync([roleId], cancellationToken);
        if (role?.Name is not { } roleName || !FleetRoles.All.Contains(roleName))
            return Failure("UnknownRole", "Role not found.");
        if (roleName == FleetRoles.SuperAdmin)
            return Failure("ProtectedRole", "Super Admin always has full access.");

        var keys = permissions.ToHashSet(StringComparer.Ordinal);
        var selected = FleetPermissions.Configurable.Where(permission => keys.Contains(permission.Key)).ToArray();
        if (selected.Length != keys.Count)
            return Failure("UnknownPermission", "Choose only permissions that can be changed.");

        var grants = selected.Aggregate(RoleGrants.None, (current, permission) => current | permission.Grant);
        if (grants.HasFlag(RoleGrants.OperationsWrite) && !grants.HasFlag(RoleGrants.OperationsRead | RoleGrants.OperationalCosts))
            return Failure("PermissionDependency", "Editing fleet operations requires fleet read access and operational costs.");
        if (grants.HasFlag(RoleGrants.Billing) && !grants.HasFlag(RoleGrants.OperationalCosts))
            return Failure("PermissionDependency", "Managing billing requires operational costs.");
        if (grants.HasFlag(RoleGrants.MaintenancePredictions) && !grants.HasFlag(RoleGrants.OperationsRead))
            return Failure("PermissionDependency", "Maintenance predictions require fleet read access.");

        var access = await db.StaffRoleAccess.FindAsync([roleId], cancellationToken);
        if (access is null || !string.Equals(version, Convert.ToBase64String(access.Version), StringComparison.Ordinal))
            return Conflict();

        access.Grants = grants;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
        }
    }

    private static IdentityResult Conflict() => Failure("ConcurrencyFailure", "Role access has changed. Reload and try again.");

    private static IdentityResult Failure(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });
}
