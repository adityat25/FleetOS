using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class GeneralizeFleetVehicles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Trucks_ChassisNumber",
                table: "Trucks");

            migrationBuilder.DropIndex(
                name: "IX_Trucks_EngineNumber",
                table: "Trucks");

            migrationBuilder.DropIndex(
                name: "IX_Trucks_RegistrationNumber",
                table: "Trucks");

            migrationBuilder.AlterColumn<string>(
                name: "TruckCategory",
                table: "Trucks",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationNumber",
                table: "Trucks",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "FuelType",
                table: "Trucks",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<string>(
                name: "EngineNumber",
                table: "Trucks",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "ChassisNumber",
                table: "Trucks",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<decimal>(
                name: "CapacityTon",
                table: "Trucks",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddColumn<int>(
                name: "SeatCapacity",
                table: "Trucks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehicleType",
                table: "Trucks",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Truck");

            migrationBuilder.Sql("""
                UPDATE [Trucks]
                SET [VehicleType] = [TruckCategory]
                WHERE [TruckCategory] IN (N'Trailer', N'Container');
                """);

            migrationBuilder.AlterColumn<string>(
                name: "WeightUnit",
                table: "Trips",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<decimal>(
                name: "LoadWeight",
                table: "Trips",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "ActualFuelLiters",
                table: "Trips",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.CreateTable(
                name: "TripVehicleAttachments",
                columns: table => new
                {
                    TripId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VehicleNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    VehicleType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TripVehicleAttachments", x => new { x.TripId, x.VehicleId });
                    table.ForeignKey(
                        name: "FK_TripVehicleAttachments_Trips_TripId",
                        column: x => x.TripId,
                        principalTable: "Trips",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TripVehicleAttachments_Trucks_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Trucks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Trucks_ChassisNumber",
                table: "Trucks",
                column: "ChassisNumber",
                unique: true,
                filter: "[ChassisNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Trucks_EngineNumber",
                table: "Trucks",
                column: "EngineNumber",
                unique: true,
                filter: "[EngineNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Trucks_RegistrationNumber",
                table: "Trucks",
                column: "RegistrationNumber",
                unique: true,
                filter: "[RegistrationNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TripVehicleAttachments_VehicleId",
                table: "TripVehicleAttachments",
                column: "VehicleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [TripVehicleAttachments])
                    OR EXISTS (SELECT 1 FROM [Trucks] WHERE [VehicleType] NOT IN (N'Truck', N'Trailer', N'Container')
                        OR [SeatCapacity] IS NOT NULL OR [TruckCategory] IS NULL OR [RegistrationNumber] IS NULL
                        OR [ChassisNumber] IS NULL OR [EngineNumber] IS NULL OR [FuelType] IS NULL OR [CapacityTon] IS NULL)
                    OR EXISTS (SELECT 1 FROM [Trips] WHERE [WeightUnit] IS NULL OR [LoadWeight] IS NULL OR [ActualFuelLiters] IS NULL)
                BEGIN
                    THROW 51000, 'The fleet contains data the previous schema cannot represent. Restore a pre-upgrade backup to roll back.', 1;
                END;
                """);

            migrationBuilder.DropTable(
                name: "TripVehicleAttachments");

            migrationBuilder.DropIndex(
                name: "IX_Trucks_ChassisNumber",
                table: "Trucks");

            migrationBuilder.DropIndex(
                name: "IX_Trucks_EngineNumber",
                table: "Trucks");

            migrationBuilder.DropIndex(
                name: "IX_Trucks_RegistrationNumber",
                table: "Trucks");

            migrationBuilder.DropColumn(
                name: "SeatCapacity",
                table: "Trucks");

            migrationBuilder.DropColumn(
                name: "VehicleType",
                table: "Trucks");

            migrationBuilder.AlterColumn<string>(
                name: "TruckCategory",
                table: "Trucks",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationNumber",
                table: "Trucks",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FuelType",
                table: "Trucks",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EngineNumber",
                table: "Trucks",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ChassisNumber",
                table: "Trucks",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CapacityTon",
                table: "Trucks",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "WeightUnit",
                table: "Trips",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "LoadWeight",
                table: "Trips",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ActualFuelLiters",
                table: "Trips",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Trucks_ChassisNumber",
                table: "Trucks",
                column: "ChassisNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Trucks_EngineNumber",
                table: "Trucks",
                column: "EngineNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Trucks_RegistrationNumber",
                table: "Trucks",
                column: "RegistrationNumber",
                unique: true);
        }
    }
}
