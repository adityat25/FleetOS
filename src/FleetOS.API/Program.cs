using FleetOS.AI.DependencyInjection;
using FleetOS.API.Authentication;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using FleetOS.Infrastructure.DependencyInjection;
using FleetOS.Infrastructure.Persistence;
using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.API;

public class Program
{
    public static async Task<int> Main(
        string[] args)
    {
        const string bootstrapCommand = "--bootstrap-admin";
        const string seedCommand = "--seed-dev-admin";
        var bootstrapAdmin = args.Contains(bootstrapCommand, StringComparer.Ordinal);
        var seedAdmin = args.Contains(seedCommand, StringComparer.Ordinal);
        var builder =
            WebApplication
                .CreateBuilder(args.Where(argument => argument != bootstrapCommand && argument != seedCommand).ToArray());

        builder.Services
            .AddControllersWithViews();

        builder.Services
            .AddEndpointsApiExplorer();

        builder.Services
            .AddSwaggerGen();

        builder.Services
            .AddInfrastructure(
                builder.Configuration);

        builder.Services.AddWebAuthentication(builder.Configuration);
        builder.Services.AddHangfire(configuration => configuration.UseSqlServerStorage(
            builder.Configuration.GetConnectionString("HangfireConnection")
                ?? throw new InvalidOperationException("Set ConnectionStrings:HangfireConnection to the Hangfire database.")));

        builder.Services
            .AddAutoMapper(
                AppDomain
                    .CurrentDomain
                    .GetAssemblies());

        builder.Services
            .AddFleetAi(
                builder.Configuration);

        var app =
            builder.Build();

        if (seedAdmin)
        {
            if (!app.Environment.IsDevelopment())
            {
                Console.Error.WriteLine("The development administrator seed requires the Development environment.");
                return 1;
            }

            return await ProvisionAdministratorAsync(app, accounts => accounts.SeedDevelopmentAdminAsync(CancellationToken.None),
                "FleetOS development administrator seed completed.");
        }

        _ = app.Services.GetRequiredService<StaffSessionSettings>();

        if (bootstrapAdmin)
            return await BootstrapAdministratorAsync(app);

        if (app.Environment.IsDevelopment())
        {
            using var scope =
                app.Services.CreateScope();

            var db =
                scope.ServiceProvider
                    .GetRequiredService<FleetDbContext>();

            await db.Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<FleetIdentityDbContext>().Database.MigrateAsync();

            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapControllers();
        app.MapHangfireDashboard("/hangfire", new DashboardOptions { Authorization = [] })
            .RequireAuthorization(FleetPermissions.Admin);

        app.MapFallback(async context =>
        {
            var request = context.Request;
            var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
            if (!(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) || !index.Exists ||
                request.Path.StartsWithSegments("/api") || request.Path.StartsWithSegments("/hangfire") ||
                request.Path.StartsWithSegments("/swagger"))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache";
            if (HttpMethods.IsGet(request.Method))
                await context.Response.SendFileAsync(index, context.RequestAborted);
        }).AllowAnonymous();

        await app.RunAsync();
        return 0;
    }

    private static async Task<int> BootstrapAdministratorAsync(WebApplication app)
    {
        var email = app.Configuration["Auth:BootstrapAdmin:Email"]?.Trim();
        var password = app.Configuration["Auth:BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            Console.Error.WriteLine("Set Auth:BootstrapAdmin:Email and Auth:BootstrapAdmin:Password before bootstrapping.");
            return 1;
        }
        if (password.Length > 128)
        {
            Console.Error.WriteLine("The administrator password must be 128 characters or fewer.");
            return 1;
        }

        return await ProvisionAdministratorAsync(app,
            accounts => accounts.BootstrapAdminAsync(email, password, CancellationToken.None),
            "FleetOS administrator created.");
    }

    private static async Task<int> ProvisionAdministratorAsync(
        WebApplication app, Func<StaffAccounts, Task<IdentityResult>> provision, string successMessage)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FleetIdentityDbContext>().Database.MigrateAsync();
        var result = await provision(scope.ServiceProvider.GetRequiredService<StaffAccounts>());
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                Console.Error.WriteLine(error.Description);
            return 1;
        }

        Console.WriteLine(successMessage);
        return 0;
    }
}
