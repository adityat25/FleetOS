using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.IdentityModel.Tokens;

namespace FleetOS.API.Authentication;

public sealed class StaffSessionSettings
{
    internal static StaffSessionSettings Read(IConfiguration configuration, bool development)
    {
        const string prefix = "Auth:Session";
        var settings = configuration.GetSection(prefix).Get<StaffSessionSettings>() ?? new();
        if (settings.AccessTokenLifetime < TimeSpan.FromSeconds(1) || settings.IdleTimeout <= TimeSpan.Zero ||
            settings.IdleTimeout > settings.AbsoluteTimeout || settings.AbsoluteTimeout > TimeSpan.FromDays(30) ||
            settings.AccessTokenLifetime > settings.AbsoluteTimeout)
            throw new InvalidOperationException($"{prefix} must specify valid access, idle, and absolute time spans.");

        if (string.IsNullOrWhiteSpace(settings.Issuer) || string.IsNullOrWhiteSpace(settings.Audience))
            throw new InvalidOperationException($"{prefix} requires an issuer and audience.");

        if (string.IsNullOrEmpty(settings.RefreshUrl) || settings.RefreshUrl.Length > 150 ||
            !Regex.IsMatch(settings.RefreshUrl, @"\A/api/auth/(?:[a-z0-9-]+/)*[a-z0-9-]+\z") ||
            settings.RefreshUrl is "/api/auth/csrf" or "/api/auth/login" or "/api/auth/logout" or "/api/auth/me" or "/api/auth/set-password")
            throw new InvalidOperationException($"{prefix}:RefreshUrl must be an unused relative route under /api/auth/.");

        if (string.IsNullOrWhiteSpace(settings.SigningKey) && development)
            settings.Key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        else
        {
            Span<byte> buffer = stackalloc byte[128];
            if (!Convert.TryFromBase64String(settings.SigningKey ?? "", buffer, out var length) || length < 32)
                throw new InvalidOperationException($"{prefix}:SigningKey must be a Base64 secret of 32 to 128 bytes.");
            settings.Key = new SymmetricSecurityKey(buffer[..length].ToArray());
        }
        return settings;
    }

    public string Issuer { get; init; } = "FleetOS";
    public string Audience { get; init; } = "FleetOS.API";
    public string? SigningKey { get; init; }
    public string RefreshUrl { get; init; } = "/api/auth/refresh";
    public TimeSpan AccessTokenLifetime { get; init; } = TimeSpan.FromMinutes(10);
    public TimeSpan IdleTimeout { get; init; } = TimeSpan.FromMinutes(30);
    public TimeSpan AbsoluteTimeout { get; init; } = TimeSpan.FromHours(8);
    public bool ExtendOnActivity { get; init; } = true;
    internal SymmetricSecurityKey Key { get; private set; } = null!;
}
