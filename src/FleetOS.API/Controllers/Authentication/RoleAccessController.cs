using System.ComponentModel.DataAnnotations;
using FleetOS.API.Authentication;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Authentication;

[ApiController]
[Authorize(Policy = FleetPermissions.Admin)]
[Route("api/role-access")]
public sealed class RoleAccessController(StaffRolePermissions access, ILogger<RoleAccessController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) => Ok(new
    {
        roles = await access.ListAsync(cancellationToken),
        permissions = FleetPermissions.Configurable.Select(permission => new { permission.Key, permission.Label, permission.Description }),
        administrativePermission = FleetPermissions.Admin
    });

    [HttpPut("{roleId:guid}")]
    public async Task<IActionResult> Update(Guid roleId, UpdateRoleAccessRequest request, CancellationToken cancellationToken)
    {
        var result = await access.UpdateAsync(roleId, request.Permissions, request.Version, cancellationToken);
        if (!result.Succeeded)
        {
            var error = result.Errors.Single();
            var status = error.Code switch
            {
                "UnknownRole" => StatusCodes.Status404NotFound,
                "ProtectedRole" => StatusCodes.Status403Forbidden,
                "ConcurrencyFailure" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            return StatusCode(status, new { errors = new[] { error.Description } });
        }

        User.TryGetStaffId(out var administrator);
        logger.LogInformation("Role {RoleId} access updated by {AdministratorId}. Grants {Permissions}",
            roleId, administrator, string.Join(",", request.Permissions));
        return NoContent();
    }

    public sealed record UpdateRoleAccessRequest(
        [Required, MaxLength(7)] string[] Permissions,
        [Required, StringLength(12, MinimumLength = 12)] string Version);
}
