using FleetOS.AI.DependencyInjection;
using FleetOS.AI.Interfaces;
using FleetOS.Infrastructure.DependencyInjection;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.API;

public class Program
{
    public static void Main(
        string[] args)
    {
        var builder =
            WebApplication
                .CreateBuilder(args);

        builder.Services
            .AddControllers();

        builder.Services
            .AddEndpointsApiExplorer();

        builder.Services
            .AddSwaggerGen();

        builder.Services
            .AddInfrastructure(
                builder.Configuration);

        builder.Services
            .AddAutoMapper(
                AppDomain
                    .CurrentDomain
                    .GetAssemblies());

        builder.Services
            .AddFleetAi(
                builder.Configuration);

        var app = builder.Build();

        using (
            var scope =
                app.Services.CreateScope())
        {
            var qdrant =
                scope.ServiceProvider
                    .GetRequiredService<
                        IQdrantService>();

            await qdrant
                .CreateCollectionsAsync();
        }

        if (app.Environment
                .IsDevelopment())
        {
            using var scope =
                app.Services
                    .CreateScope();

            var db =
                scope.ServiceProvider
                    .GetRequiredService<
                        FleetDbContext>();

            db.Database.Migrate();

            app.UseSwagger();

            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();

        app.MapControllers();

        app.Run();
    }
}