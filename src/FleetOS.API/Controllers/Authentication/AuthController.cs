using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FleetOS.API.Authentication;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;

namespace FleetOS.API.Controllers.Authentication;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAntiforgery antiforgery,
    UserManager<StaffUser> users,
    SignInManager<StaffUser> signIn,
    StaffAccounts accounts,
    StaffSessions sessions,
    StaffSessionSettings settings,
    IWebHostEnvironment environment,
    IAuthorizationService authorization) : ControllerBase
{
    private static readonly string[] Permissions = FleetPermissions.Configurable.Select(permission => permission.Key)
        .Prepend(FleetPermissions.Admin).ToArray();

    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult Csrf() => Ok(new
    {
        token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken,
        settings.RefreshUrl
    });

    [AllowAnonymous]
    [EnableRateLimiting(WebAuthenticationExtensions.AuthRateLimit)]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim();
        var username = request.Username?.Trim();
        if (string.IsNullOrEmpty(email) == string.IsNullOrEmpty(username))
            return BadRequest(new { errors = new[] { "Enter either an email address or a username." } });

        var user = string.IsNullOrEmpty(username) ? await users.FindByEmailAsync(email!) : await users.FindByNameAsync(username);
        if (user is null || !user.IsEnabled || (user.Id == StaffAccounts.DevelopmentAccountId && !environment.IsDevelopment()))
            return Unauthorized();

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded || user.TwoFactorEnabled ||
            await accounts.FindAsync(user.Id, cancellationToken) is not { } account)
            return Unauthorized();

        await sessions.RevokeAsync(HttpContext, clearCookie: false);
        var (session, refreshToken) = await sessions.StartAsync(user, cancellationToken);
        await signIn.SignInWithClaimsAsync(user,
            new AuthenticationProperties { ExpiresUtc = session.AbsoluteExpiresAt },
            [new Claim(StaffSessions.SessionClaim, session.Id.ToString())]);
        StaffSessions.SetRefreshCookie(HttpContext, refreshToken);
        return Ok(await sessions.IssueAccessTokenAsync(session, account, cancellationToken));
    }

    [AllowAnonymous]
    [EnableRateLimiting(WebAuthenticationExtensions.AuthRateLimit)]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshRequest? request) =>
        await sessions.RefreshAsync(HttpContext, request?.SessionId) is { } token ? Ok(token) : Unauthorized();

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

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await sessions.RevokeAsync(HttpContext);
        await signIn.SignOutAsync();
        return NoContent();
    }

    public sealed record LoginRequest(
        [EmailAddress, StringLength(254)] string? Email,
        [StringLength(254)] string? Username,
        [Required, StringLength(128)] string Password);

    public sealed record RefreshRequest(Guid? SessionId);

    public sealed record SetPasswordRequest(
        Guid UserId,
        [Required, StringLength(4096)] string Token,
        [Required, StringLength(128, MinimumLength = 12)] string Password);
}
