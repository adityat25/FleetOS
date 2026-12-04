using System.Security.Claims;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;

namespace FleetOS.API.Authentication;

internal sealed class StaffPermissionClaims(StaffRolePermissions permissions, IHttpContextAccessor context) : IClaimsTransformation
{
    private string? loadedRole;
    private string[]? loadedPermissions;

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true || principal.Identities.Any(identity => identity is PermissionIdentity))
            return principal;

        var role = FleetRoles.All.FirstOrDefault(principal.IsInRole);
        if (role is null)
            return principal;

        if (loadedRole != role || loadedPermissions is null)
        {
            loadedPermissions = await permissions.GetAsync(role, context.HttpContext?.RequestAborted ?? CancellationToken.None);
            loadedRole = role;
        }

        return new ClaimsPrincipal(principal.Identities.Append(new PermissionIdentity(loadedPermissions)));
    }

    public static bool Has(ClaimsPrincipal? principal, string permission) =>
        principal?.Identities.OfType<PermissionIdentity>().Any(identity => identity.HasClaim("permission", permission)) == true;

    private sealed class PermissionIdentity(IEnumerable<string> permissions)
        : ClaimsIdentity(permissions.Select(permission => new Claim("permission", permission)));
}
