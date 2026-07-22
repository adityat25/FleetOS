using FleetOS.Application;
using FleetOS.Infrastructure.DependencyInjection;
using Hangfire;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAutoMapper(
    AppDomain.CurrentDomain.GetAssemblies());

builder.Services.AddInfrastructure(
    builder.Configuration);

builder.Services.AddHangfire(x =>
    x.UseSqlServerStorage(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

builder.Services.AddHangfireServer();

var app = builder.Build();

app.UseHangfireDashboard("/hangfire");

app.MapGet("/",
    () => Results.Redirect("/hangfire"));

app.Run();