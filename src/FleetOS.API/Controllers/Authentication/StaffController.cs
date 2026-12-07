using System.ComponentModel.DataAnnotations;
using FleetOS.API.Authentication;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Authentication;

[ApiController]
[Authorize(Policy = FleetPermissions.Admin)]
[Route("api/staff")]
public sealed class StaffController(StaffAccounts accounts, ILogger<StaffController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await accounts.ListAsync(cancellationToken));

    [HttpGet("roles")]
    public async Task<IActionResult> Roles(CancellationToken cancellationToken) =>
        Ok(await accounts.ListRolesAsync(CanManageSuperAdmins, cancellationToken));

    private bool CanManageSuperAdmins => User.IsInRole(FleetRoles.SuperAdmin);

    [HttpPost("invitations")]
    public async Task<IActionResult> Invite(InviteRequest request, CancellationToken cancellationToken)
    {
        var (result, userId, token) = await accounts.InviteAsync(request.Email.Trim(), request.RoleId, CanManageSuperAdmins, cancellationToken);
        if (!result.Succeeded)
            return Error(result);

        User.TryGetStaffId(out var administrator);
        logger.LogInformation("Staff account {UserId} invited by {AdministratorId}", userId, administrator);
        return StatusCode(StatusCodes.Status201Created, new { userId, token });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateStaffRequest request, CancellationToken cancellationToken)
    {
        var result = await accounts.UpdateAsync(id, request.RoleId, request.IsEnabled!.Value, CanManageSuperAdmins, cancellationToken);
        if (!result.Succeeded)
            return Error(result);

        User.TryGetStaffId(out var administrator);
        logger.LogInformation("Staff account {UserId} updated by {AdministratorId}", id, administrator);
        return NoContent();
    }

    [HttpPut("{id:guid}/activation")]
    public async Task<IActionResult> SetEnabled(Guid id, StaffActivationRequest request, CancellationToken cancellationToken)
    {
        User.TryGetStaffId(out var administrator);
        if (id == administrator && !request.Active!.Value)
            return Conflict(new { message = "You cannot deactivate your own account." });

        var result = await accounts.UpdateAsync(id, null, request.Active!.Value, CanManageSuperAdmins, cancellationToken);
        if (!result.Succeeded)
            return Error(result);
        logger.LogInformation("Staff account {UserId} activation updated by {AdministratorId}", id, administrator);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        User.TryGetStaffId(out var administrator);
        if (id == administrator)
            return Conflict(new { message = "You cannot delete your own account." });

        var result = await accounts.DeleteAsync(id, CanManageSuperAdmins, cancellationToken);
        if (!result.Succeeded)
            return Error(result);
        logger.LogInformation("Staff account {UserId} deleted by {AdministratorId}", id, administrator);
        return NoContent();
    }

    public sealed record StaffActivationRequest([Required] bool? Active);

    [HttpPost("{id:guid}/password-setup")]
    public async Task<IActionResult> IssuePasswordSetup(Guid id, CancellationToken cancellationToken)
    {
        var (result, token) = await accounts.IssuePasswordSetupAsync(id, CanManageSuperAdmins, cancellationToken);
        if (!result.Succeeded)
            return Error(result);

        User.TryGetStaffId(out var administrator);
        logger.LogInformation("Password setup issued for {UserId} by {AdministratorId}", id, administrator);
        return Ok(new { userId = id, token });
    }

    private IActionResult Error(IdentityResult result)
    {
        var body = new { errors = result.Errors.Select(error => error.Description) };
        if (result.Errors.Any(error => error.Code == "ProtectedAccount"))
            return StatusCode(StatusCodes.Status403Forbidden, body);
        if (result.Errors.Any(error => error.Code == "UnknownUser"))
            return NotFound(body);
        if (result.Errors.Any(error => error.Code is "DuplicateUserName" or "DuplicateEmail" or
            "LastAdmin" or "LastSuperAdmin" or "DisabledUser" or "ConcurrencyFailure"))
            return Conflict(body);

        return BadRequest(body);
    }

    public sealed record InviteRequest([Required, EmailAddress, StringLength(254)] string Email, Guid RoleId);

    public sealed record UpdateStaffRequest(Guid RoleId, [Required] bool? IsEnabled);
}
