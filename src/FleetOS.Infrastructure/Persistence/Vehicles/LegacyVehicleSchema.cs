using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Persistence.Vehicles;

internal static class LegacyVehicleSchema
{
    // Existing deployments retain the original table and column names.
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Vehicle>().ToTable("Trucks");
        modelBuilder.Entity<VehicleDocument>().ToTable("TruckDocuments");
        modelBuilder.Entity<VehicleLoan>().ToTable("TruckLoans");
        modelBuilder.Entity<VehicleBreakdown>().ToTable("TruckBreakdowns");
        modelBuilder.Entity<VehicleOdometerHistory>().ToTable("TruckOdometerHistories");

        foreach (var entity in modelBuilder.Model.GetEntityTypes().Where(type => type.ClrType != typeof(TripVehicleAttachment)))
        {
            foreach (var property in entity.GetProperties())
            {
                var name = property.Name switch
                {
                    "VehicleId" => "TruckId",
                    "VehicleNumber" => "TruckNumber",
                    "VehicleCategory" => "TruckCategory",
                    "VehicleStatus" => "TruckStatus",
                    "VehicleLoanId" => "TruckLoanId",
                    "VehicleOdometerHistoryId" => "TruckOdometerHistoryId",
                    _ => null
                };
                if (name is not null)
                    property.SetColumnName(name);
            }
        }
    }
}
