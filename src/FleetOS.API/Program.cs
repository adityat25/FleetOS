using FleetOS.AI.DependencyInjection;
using FleetOS.API.Authentication;
using FleetOS.API.Common;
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
        const string bootstrapSuperAdminCommand = "--bootstrap-super-admin";
        const string seedCommand = "--seed-dev-admin";
        var provisioning = args.Where(argument => argument is bootstrapCommand or bootstrapSuperAdminCommand or seedCommand).ToArray();
        if (provisioning.Length > 1)
        {
            Console.Error.WriteLine("Use one administrator provisioning command at a time.");
            return 1;
        }

        var command = provisioning.SingleOrDefault();
        var builder =
            WebApplication
                .CreateBuilder(args.Where(argument => argument != command).ToArray());

        builder.Services
            .AddControllersWithViews(options => options.Filters.Add<RecordRelationshipConflictFilter>());

        builder.Services
            .AddEndpointsApiExplorer();

        builder.Services
            .AddSwaggerGen();

        builder.Services
            .AddInfrastructure(
                builder.Configuration);

        builder.Services.AddWebAuthentication(builder.Configuration);
        builder.Services.AddScoped<FleetOS.API.Controllers.AI.FleetCopilotCoordinator>();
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

        if (command == seedCommand)
        {
            if (!app.Environment.IsDevelopment())
            {
                Console.Error.WriteLine("The development account seed requires the Development environment.");
                return 1;
            }

            return await ProvisionAdministratorAsync(app, accounts => accounts.SeedDevelopmentAccountAsync(CancellationToken.None),
                "FleetOS development Super Admin seed completed.");
        }

        _ = app.Services.GetRequiredService<StaffSessionSettings>();

        if (command is bootstrapCommand or bootstrapSuperAdminCommand)
            return await BootstrapAdministratorAsync(app, command == bootstrapSuperAdminCommand);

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
            .RequireAuthorization(FleetPermissions.BackgroundJobs);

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

    private static async Task<int> BootstrapAdministratorAsync(WebApplication app, bool superAdmin)
    {
        var setting = superAdmin ? "Auth:BootstrapSuperAdmin" : "Auth:BootstrapAdmin";
        var email = app.Configuration[$"{setting}:Email"]?.Trim();
        var password = app.Configuration[$"{setting}:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            Console.Error.WriteLine($"Set {setting}:Email and {setting}:Password before bootstrapping.");
            return 1;
        }
        if (password.Length > 128)
        {
            Console.Error.WriteLine("The administrator password must be 128 characters or fewer.");
            return 1;
        }

        return await ProvisionAdministratorAsync(app,
            accounts => superAdmin
                ? accounts.BootstrapSuperAdminAsync(email, password, CancellationToken.None)
                : accounts.BootstrapAdminAsync(email, password, CancellationToken.None),
            superAdmin ? "FleetOS Super Admin created." : "FleetOS administrator created.");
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
