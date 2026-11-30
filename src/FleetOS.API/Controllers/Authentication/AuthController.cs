using System.ComponentModel.DataAnnotations;
using FleetOS.API.Authentication;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FleetOS.API.Controllers.Authentication;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAntiforgery antiforgery,
    UserManager<StaffUser> users,
    SignInManager<StaffUser> signIn,
    StaffAccounts accounts,
    IAuthorizationService authorization) : ControllerBase
{
    private static readonly string[] Permissions =
        [FleetPermissions.Admin, FleetPermissions.OperationsRead, FleetPermissions.OperationsWrite, FleetPermissions.Billing];

    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult Csrf() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous]
    [EnableRateLimiting(WebAuthenticationExtensions.AuthRateLimit)]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsEnabled)
            return Unauthorized();

        var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? NoContent() : Unauthorized();
    }

    [AllowAnonymous]
    [EnableRateLimiting(WebAuthenticationExtensions.AuthRateLimit)]
    [HttpPost("set-password")]
    public async Task<IActionResult> SetPassword(SetPasswordRequest request)
    {
        var result = await accounts.SetPasswordAsync(request.UserId, request.Token, request.Password);
        if (result.Succeeded)
            return NoContent();

        return BadRequest(new { errors = result.Errors.Select(error => error.Description) });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!User.TryGetStaffId(out var userId))
            return Unauthorized();

        var user = await accounts.FindAsync(userId, cancellationToken);
        if (user is not { IsEnabled: true, EmailConfirmed: true })
            return Unauthorized();

        var permissions = new List<string>();
        foreach (var permission in Permissions)
        {
            if ((await authorization.AuthorizeAsync(User, permission)).Succeeded)
                permissions.Add(permission);
        }

        return Ok(new { user.Id, user.Email, user.RoleId, user.Role, permissions });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    public sealed record LoginRequest(
        [Required, EmailAddress, StringLength(254)] string Email,
        [Required, StringLength(128)] string Password);

    public sealed record SetPasswordRequest(
        Guid UserId,
        [Required, StringLength(4096)] string Token,
        [Required, StringLength(128, MinimumLength = 12)] string Password);
}
