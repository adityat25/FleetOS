using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FleetOS.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace FleetOS.API.Authentication;

public sealed class StaffSessions(
    FleetIdentityDbContext db, StaffAccounts accounts, StaffSessionSettings settings,
    StaffRolePermissions permissions, IDataProtectionProvider protection, TimeProvider clock, IWebHostEnvironment environment)
{
    internal const string SessionClaim = "sid";
    private const string RefreshCookie = "__Host-FleetOS-Refresh";
    private readonly IDataProtector refreshProtector = protection.CreateProtector("FleetOS.StaffRefresh.v1");

    internal async Task<(StaffSession Session, string RefreshToken)> StartAsync(StaffUser user, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var id = Guid.NewGuid();
        var refreshToken = CreateRefreshToken(id);
        var session = new StaffSession
        {
            Id = id,
            StaffUserId = user.Id,
            SecurityStamp = user.SecurityStamp!,
            RefreshTokenHash = Hash(refreshToken),
            IdleExpiresAt = now.Add(settings.IdleTimeout),
            AbsoluteExpiresAt = now.Add(settings.AbsoluteTimeout)
        };

        await db.StaffSessions.Where(row => row.StaffUserId == user.Id && row.IdleExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
        db.StaffSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return (session, refreshToken);
    }

    internal async Task<AccessTokenResponse?> RefreshAsync(HttpContext context, Guid? expectedSessionId)
    {
        var cancellationToken = context.RequestAborted;
        var token = context.Request.Cookies[RefreshCookie];
        if (!TryReadRefreshToken(token, out var sessionId) ||
            (expectedSessionId.HasValue && expectedSessionId != sessionId))
            return null;

        var now = clock.GetUtcNow();
        var active = Active(now).Where(session => session.Id == sessionId);
        var session = await active.SingleOrDefaultAsync(cancellationToken);
        if (session is null)
            return null;

        var account = await accounts.FindAsync(session.StaffUserId, cancellationToken);
        if (account is null)
            return null;

        var currentHash = Hash(token!);
        var nextToken = CreateRefreshToken(sessionId);
        var nextHash = Hash(nextToken);
        var nextExpiry = now.Add(settings.IdleTimeout);
        var changed = await active.Where(row => row.RefreshTokenHash == currentHash)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.RefreshTokenHash, nextHash)
                .SetProperty(row => row.IdleExpiresAt,
                    row => settings.ExtendOnActivity && row.IdleExpiresAt < nextExpiry
                        ? (nextExpiry < row.AbsoluteExpiresAt ? nextExpiry : row.AbsoluteExpiresAt)
                        : row.IdleExpiresAt), cancellationToken);
        if (changed == 0)
        {
            // Only a previously issued, authenticated refresh token can reach this replay check.
            await active.Where(row => row.RefreshTokenHash != currentHash).ExecuteDeleteAsync(cancellationToken);
            return null;
        }

        SetRefreshCookie(context, nextToken);
        return await IssueAccessTokenAsync(session, account, cancellationToken);
    }

    internal async Task<AccessTokenResponse> IssueAccessTokenAsync(
        StaffSession session, StaffAccount account, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var expires = now.Add(settings.AccessTokenLifetime);
        if (expires > session.AbsoluteExpiresAt)
            expires = session.AbsoluteExpiresAt;

        var token = new JwtSecurityToken(settings.Issuer, settings.Audience,
            [new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
             new Claim(SessionClaim, session.Id.ToString()),
             new Claim(JwtRegisteredClaimNames.Email, account.Email),
             new Claim("role", account.Role),
             new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
             new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)],
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(settings.Key, SecurityAlgorithms.HmacSha256));
        var activityInterval = settings.ExtendOnActivity ? Math.Min(60, settings.IdleTimeout.TotalSeconds / 3) : (double?)null;
        return new AccessTokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, session.Id, activityInterval,
            await permissions.GetAsync(account.Role, cancellationToken));
    }

    internal async Task<bool> ValidateAsync(HttpContext context, ClaimsPrincipal principal)
    {
        if (!principal.TryGetStaffId(out var userId) || !TryGetSessionId(principal, out var sessionId))
            return false;

        var now = clock.GetUtcNow();
        var active = Active(now).Where(session => session.Id == sessionId && session.StaffUserId == userId);
        var endpoint = context.GetEndpoint();
        if (!settings.ExtendOnActivity || endpoint is null ||
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            return await active.AnyAsync(context.RequestAborted);

        var nextExpiry = now.Add(settings.IdleTimeout);
        return await active.ExecuteUpdateAsync(update => update.SetProperty(session => session.IdleExpiresAt,
            session => session.IdleExpiresAt >= nextExpiry ? session.IdleExpiresAt :
                (nextExpiry < session.AbsoluteExpiresAt ? nextExpiry : session.AbsoluteExpiresAt)), context.RequestAborted) != 0;
    }

    internal async Task RevokeAsync(HttpContext context, bool clearCookie = true)
    {
        if (TryGetSessionId(context.User, out var id) ||
            TryReadRefreshToken(context.Request.Cookies[RefreshCookie], out id))
        {
            await db.StaffSessions.Where(session => session.Id == id).ExecuteDeleteAsync(context.RequestAborted);
        }
        if (clearCookie)
            context.Response.Cookies.Delete(RefreshCookie, RefreshCookieOptions());
    }

    internal static bool TryGetSessionId(ClaimsPrincipal principal, out Guid id) =>
        Guid.TryParse(principal.FindFirstValue(SessionClaim), out id);

    internal static void SetRefreshCookie(HttpContext context, string value) =>
        context.Response.Cookies.Append(RefreshCookie, value, RefreshCookieOptions());

    private IQueryable<StaffSession> Active(DateTimeOffset now) => db.StaffSessions.AsNoTracking()
        .Where(session => session.IdleExpiresAt > now && session.AbsoluteExpiresAt > now &&
            session.StaffUser.IsEnabled && session.StaffUser.EmailConfirmed &&
            (environment.IsDevelopment() || session.StaffUserId != StaffAccounts.DevelopmentAccountId) &&
            session.SecurityStamp == session.StaffUser.SecurityStamp);

    private string CreateRefreshToken(Guid id) =>
        refreshProtector.Protect($"{id:N}.{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}");

    private bool TryReadRefreshToken(string? token, out Guid id)
    {
        id = default;
        if (string.IsNullOrEmpty(token) || token.Length > 512)
            return false;

        try
        {
            var value = refreshProtector.Unprotect(token);
            return value.Length == 97 && value[32] == '.' && Guid.TryParseExact(value.AsSpan(0, 32), "N", out id);
        }
        catch (Exception error) when (error is CryptographicException or FormatException)
        {
            return false;
        }
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static CookieOptions RefreshCookieOptions() =>
        new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" };
}

internal sealed record AccessTokenResponse(
    string AccessToken, DateTimeOffset ExpiresAt, Guid SessionId, double? ActivityRefreshAfterSeconds, string[] Permissions);
