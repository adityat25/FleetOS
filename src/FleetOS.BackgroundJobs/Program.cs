using FleetOS.Application;
using FleetOS.BackgroundJobs.Extensions;
using FleetOS.Infrastructure.DependencyInjection;
using Hangfire;

var builder =
    WebApplication.CreateBuilder(args);

builder.Services.AddAutoMapper(
    AppDomain.CurrentDomain.GetAssemblies());

builder.Services.AddInfrastructure(
    builder.Configuration);

builder.Services.AddFleetBackgroundJobs();

builder.Services.AddHangfire(config =>
    config.UseSqlServerStorage(
        builder.Configuration
            .GetConnectionString(
                "DefaultConnection")));

builder.Services.AddHangfireServer();

var app = builder.Build();

app.UseHangfireDashboard("/hangfire");

app.RegisterRecurringJobs();

app.MapGet("/",
    () => Results.Redirect("/hangfire"));

app.Run();