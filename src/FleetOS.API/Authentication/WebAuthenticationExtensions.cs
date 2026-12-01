using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json.Serialization.Metadata;
using System.Threading.RateLimiting;
using FleetOS.API.Common;
using FleetOS.API.Controllers.Authentication;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using FleetOS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FleetOS.API.Authentication;

internal static class WebAuthenticationExtensions
{
    public const string CsrfHeader = "X-CSRF-TOKEN";
    public const string AuthRateLimit = "StaffAuthentication";

    public static IServiceCollection AddWebAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFleetIdentity(configuration);
        services.AddSingleton(provider => StaffSessionSettings.Read(provider.GetRequiredService<IConfiguration>(),
            provider.GetRequiredService<IWebHostEnvironment>().IsDevelopment()));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<StaffSessions>();
        services.AddHttpContextAccessor();
        services.AddScoped<ActorAuditInterceptor>();
        services.ConfigureDbContext<FleetDbContext>((provider, options) =>
            options.AddInterceptors(provider.GetRequiredService<ActorAuditInterceptor>()));

        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<StaffSessionSettings>((options, session) =>
        {
            options.Cookie.Name = "__Host-FleetOS";
            options.Cookie.Path = "/";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = session.AbsoluteTimeout;
            options.SlidingExpiration = false;
            options.Events.OnValidatePrincipal = async context =>
            {
                if (context.Principal is not { } principal || !StaffSessions.TryGetSessionId(principal, out _))
                {
                    await SecurityStampValidator.ValidatePrincipalAsync(context);
                    return;
                }

                var sessions = context.HttpContext.RequestServices.GetRequiredService<StaffSessions>();
                if (!await sessions.ValidateAsync(context.HttpContext, principal))
                    context.RejectPrincipal();
            };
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

        const string scheme = "FleetStaff";
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = scheme;
            options.DefaultChallengeScheme = scheme;
            options.DefaultForbidScheme = scheme;
        }).AddPolicyScheme(scheme, null, options => options.ForwardDefaultSelector = context =>
            context.Request.Headers.ContainsKey("Authorization")
                ? JwtBearerDefaults.AuthenticationScheme : IdentityConstants.ApplicationScheme)
          .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
          .Configure<StaffSessionSettings>((options, session) =>
          {
              options.MapInboundClaims = false;
              options.IncludeErrorDetails = false;
              options.SaveToken = false;
              options.TokenValidationParameters = new TokenValidationParameters
              {
                  ValidIssuer = session.Issuer,
                  ValidAudience = session.Audience,
                  IssuerSigningKey = session.Key,
                  ValidateIssuer = true,
                  ValidateAudience = true,
                  ValidateLifetime = true,
                  ValidateIssuerSigningKey = true,
                  IgnoreTrailingSlashWhenValidatingAudience = false,
                  ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                  ClockSkew = TimeSpan.Zero,
                  AuthenticationType = JwtBearerDefaults.AuthenticationScheme,
                  NameClaimType = JwtRegisteredClaimNames.Email,
                  RoleClaimType = "role"
              };
              options.Events = new JwtBearerEvents
              {
                  OnTokenValidated = async context =>
                  {
                      var sessions = context.HttpContext.RequestServices.GetRequiredService<StaffSessions>();
                      if (context.Principal is null || !await sessions.ValidateAsync(context.HttpContext, context.Principal))
                          context.Fail("The staff session is invalid or has expired.");
                  }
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
        services.AddOptions<MvcOptions>().Configure<StaffSessionSettings>((options, session) =>
        {
            options.Filters.Add<CookieAntiforgery>(1000);
            options.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
            options.Conventions.Add(new RefreshRoute(session.RefreshUrl));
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
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out id) && id != Guid.Empty;

    private sealed class RefreshRoute(string url) : IApplicationModelConvention
    {
        public void Apply(ApplicationModel application)
        {
            var controller = application.Controllers.Single(model => model.ControllerType.AsType() == typeof(AuthController));
            var action = controller.Actions.Single(model => model.ActionName == nameof(AuthController.Refresh));
            action.Selectors.Single().AttributeRouteModel!.Template = "~" + url;
        }
    }

    private sealed class CookieAntiforgery(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var http = context.HttpContext;
            var method = http.Request.Method;
            if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method))
                return;

            if (http.User.Identity?.AuthenticationType == JwtBearerDefaults.AuthenticationScheme &&
                http.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is null)
                return;

            try
            {
                await antiforgery.ValidateRequestAsync(http);
            }
            catch (AntiforgeryValidationException)
            {
                context.Result = new AntiforgeryValidationFailedResult();
            }
        }
    }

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
                LegacyVehicleJson.AddAliases(type);
            });
        }
    }
}
