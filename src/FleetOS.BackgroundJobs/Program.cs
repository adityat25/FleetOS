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

builder.Services.AddHangfire(configuration => configuration.UseSqlServerStorage(
    builder.Configuration.GetConnectionString("HangfireConnection")
        ?? throw new InvalidOperationException("Set ConnectionStrings:HangfireConnection to the Hangfire database.")));

builder.Services.AddHangfireServer();

var app = builder.Build();

app.RegisterRecurringJobs();

app.Run();
