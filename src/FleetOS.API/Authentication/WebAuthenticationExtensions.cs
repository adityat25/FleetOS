using System.Security.Claims;
using System.Text.Json.Serialization.Metadata;
using System.Threading.RateLimiting;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using FleetOS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FleetOS.API.Authentication;

internal static class WebAuthenticationExtensions
{
    public const string CsrfHeader = "X-CSRF-TOKEN";
    public const string AuthRateLimit = "StaffAuthentication";

    public static IServiceCollection AddWebAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFleetIdentity(configuration);
        services.AddHttpContextAccessor();
        services.AddScoped<ActorAuditInterceptor>();
        services.ConfigureDbContext<FleetDbContext>((provider, options) =>
            options.AddInterceptors(provider.GetRequiredService<ActorAuditInterceptor>()));

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-FleetOS";
            options.Cookie.Path = "/";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = CsrfHeader;
            options.Cookie.Name = "__Host-FleetOS-Csrf";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
        services.Configure<MvcOptions>(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            options.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
        });
        services.AddSingleton<IConfigureOptions<JsonOptions>, OperationalCostJsonOptions>();

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireRole(FleetRoles.Admin, FleetRoles.Operations, FleetRoles.Finance, FleetRoles.Viewer)
                .Build())
            .AddPolicy(FleetPermissions.Admin, policy => policy.RequireRole(FleetRoles.Admin))
            .AddPolicy(FleetPermissions.OperationsRead, policy =>
                policy.RequireRole(FleetRoles.Admin, FleetRoles.Operations, FleetRoles.Viewer))
            .AddPolicy(FleetPermissions.OperationsWrite, policy => policy.RequireRole(FleetRoles.Admin, FleetRoles.Operations))
            .AddPolicy(FleetPermissions.Billing, policy => policy.RequireRole(FleetRoles.Admin, FleetRoles.Finance));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 30,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        });

        return services;
    }

    public static bool TryGetStaffId(this ClaimsPrincipal principal, out Guid id) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out id) && id != Guid.Empty;

    private sealed class OperationalCostJsonOptions(IHttpContextAccessor accessor) : IConfigureOptions<JsonOptions>
    {
        public void Configure(JsonOptions options)
        {
            var resolver = options.JsonSerializerOptions.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver();
            options.JsonSerializerOptions.TypeInfoResolver = resolver.WithAddedModifier(type =>
            {
                foreach (var property in type.Properties)
                {
                    if (property.AttributeProvider?.IsDefined(typeof(OperationalCostAttribute), inherit: true) != true)
                        continue;

                    var original = property.ShouldSerialize;
                    property.ShouldSerialize = (owner, value) =>
                    {
                        var user = accessor.HttpContext?.User;
                        return user is not null &&
                            (user.IsInRole(FleetRoles.Admin) || user.IsInRole(FleetRoles.Operations) || user.IsInRole(FleetRoles.Finance)) &&
                            (original is null || original(owner, value));
                    };
                }
            });
        }
    }
}
