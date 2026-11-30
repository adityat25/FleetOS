using FleetOS.AI.DependencyInjection;
using FleetOS.AI.Interfaces;
using FleetOS.API.Authentication;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using FleetOS.Infrastructure.DependencyInjection;
using FleetOS.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.API;

public class Program
{
    public static async Task<int> Main(
        string[] args)
    {
        const string bootstrapCommand = "--bootstrap-admin";
        var bootstrapAdmin = args.Contains(bootstrapCommand, StringComparer.Ordinal);
        var builder =
            WebApplication
                .CreateBuilder(args.Where(argument => argument != bootstrapCommand).ToArray());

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
            builder.Configuration.GetConnectionString("DefaultConnection")));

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

        using (var scope = app.Services.CreateScope())
        {
            var qdrant = scope.ServiceProvider.GetRequiredService<IQdrantService>();
            await qdrant.CreateCollectionsAsync();
        }

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapControllers();
        app.MapHangfireDashboard("/hangfire", new DashboardOptions { Authorization = [] })
            .RequireAuthorization(FleetPermissions.Admin);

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

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FleetIdentityDbContext>().Database.MigrateAsync();
        var result = await scope.ServiceProvider.GetRequiredService<StaffAccounts>()
            .BootstrapAdminAsync(email, password, CancellationToken.None);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                Console.Error.WriteLine(error.Description);
            return 1;
        }

        Console.WriteLine("FleetOS administrator created.");
        return 0;
    }
}
