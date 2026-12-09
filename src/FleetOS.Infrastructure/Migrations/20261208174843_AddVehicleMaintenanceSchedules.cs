using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FleetOS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleMaintenanceSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EngineVariant",
                table: "Vehicles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MaintenanceCalculatedOn",
                table: "Vehicles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MaintenanceCalculatedVersion",
                table: "Vehicles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MaintenanceConfigurationRevision",
                table: "Vehicles",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "MaintenanceInputVersion",
                table: "Vehicles",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.AddColumn<Guid>(
                name: "MaintenanceTemplateId",
                table: "Vehicles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OperatingProfile",
                table: "Vehicles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VehicleTypeId",
                table: "Vehicles",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "VehicleMaintenanceOverrides",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IntervalKm = table.Column<int>(type: "int", nullable: true),
                    IntervalMonths = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleMaintenanceOverrides", x => x.Id);
                    table.CheckConstraint("CK_MaintenanceOverrides_Interval", "([IntervalKm] IS NULL OR [IntervalKm] > 0) AND ([IntervalMonths] IS NULL OR [IntervalMonths] > 0) AND ([IntervalKm] IS NOT NULL OR [IntervalMonths] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_VehicleMaintenanceOverrides_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VehicleServicePredictions",
                columns: table => new
                {
                    VehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TargetOdometerKm = table.Column<long>(type: "bigint", nullable: true),
                    ScheduledDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ProjectedMileageDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RemainingKm = table.Column<long>(type: "bigint", nullable: true),
                    OdometerSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DateSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ServiceHistoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OverrideId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsIncomplete = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    InputVersion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleServicePredictions", x => new { x.VehicleId, x.ServiceType });
                    table.ForeignKey(
                        name: "FK_VehicleServicePredictions_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VehicleTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VehicleMaintenanceTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VehicleTypeId = table.Column<int>(type: "int", nullable: false),
                    Manufacturer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EngineVariant = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModelYearFrom = table.Column<int>(type: "int", nullable: true),
                    ModelYearTo = table.Column<int>(type: "int", nullable: true),
                    OperatingProfile = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SourceReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApplicabilityKey = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleMaintenanceTemplates", x => x.Id);
                    table.CheckConstraint("CK_MaintenanceTemplates_Years", "[ModelYearFrom] IS NULL OR [ModelYearTo] IS NULL OR [ModelYearFrom] <= [ModelYearTo]");
                    table.ForeignKey(
                        name: "FK_VehicleMaintenanceTemplates_VehicleTypes_VehicleTypeId",
                        column: x => x.VehicleTypeId,
                        principalTable: "VehicleTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VehicleMaintenanceTemplateItems",
                columns: table => new
                {
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IntervalKm = table.Column<int>(type: "int", nullable: true),
                    IntervalMonths = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleMaintenanceTemplateItems", x => new { x.TemplateId, x.ServiceType });
                    table.CheckConstraint("CK_MaintenanceTemplateItems_Interval", "([IntervalKm] IS NULL OR [IntervalKm] > 0) AND ([IntervalMonths] IS NULL OR [IntervalMonths] > 0) AND ([IntervalKm] IS NOT NULL OR [IntervalMonths] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_VehicleMaintenanceTemplateItems_VehicleMaintenanceTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "VehicleMaintenanceTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "VehicleTypes",
                columns: new[] { "Id", "Code", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, "TRUCK", true, "Truck" },
                    { 2, "VAN", true, "Van" },
                    { 3, "PICKUP", true, "Pickup" },
                    { 4, "CAR", true, "Car" },
                    { 5, "BUS", true, "Bus" },
                    { 6, "TRAILER", true, "Trailer" },
                    { 7, "CONTAINER", true, "Container" }
                });

            migrationBuilder.Sql("""
                UPDATE v
                SET [VehicleTypeId] = t.[Id]
                FROM [Vehicles] v
                JOIN [VehicleTypes] t ON UPPER(v.[VehicleType]) = t.[Code];

                IF EXISTS (SELECT 1 FROM [Vehicles] WHERE [VehicleTypeId] IS NULL)
                    THROW 51000, 'Unmapped FleetOS vehicle type. Correct the legacy category before migrating.', 1;
                """);
            migrationBuilder.AlterColumn<int>(
                name: "VehicleTypeId",
                table: "Vehicles",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            AddInputTrigger(migrationBuilder, "ServiceHistories");
            AddInputTrigger(migrationBuilder, "VehicleOdometerHistories");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_MaintenanceTemplateId",
                table: "Vehicles",
                column: "MaintenanceTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_VehicleTypeId",
                table: "Vehicles",
                column: "VehicleTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleMaintenanceOverrides_VehicleId_ServiceType",
                table: "VehicleMaintenanceOverrides",
                columns: new[] { "VehicleId", "ServiceType" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleMaintenanceTemplates_ApplicabilityKey_Version",
                table: "VehicleMaintenanceTemplates",
                columns: new[] { "ApplicabilityKey", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleMaintenanceTemplates_VehicleTypeId",
                table: "VehicleMaintenanceTemplates",
                column: "VehicleTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleTypes_Code",
                table: "VehicleTypes",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicles_VehicleMaintenanceTemplates_MaintenanceTemplateId",
                table: "Vehicles",
                column: "MaintenanceTemplateId",
                principalTable: "VehicleMaintenanceTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicles_VehicleTypes_VehicleTypeId",
                table: "Vehicles",
                column: "VehicleTypeId",
                principalTable: "VehicleTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        private static void AddInputTrigger(MigrationBuilder migrationBuilder, string table)
        {
            migrationBuilder.Sql($"""
                EXEC(N'CREATE TRIGGER [TR_{table}_MaintenanceInputs] ON [{table}]
                AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    UPDATE v SET [MaintenanceInputVersion] = NEWID()
                    FROM [Vehicles] v
                    INNER JOIN (
                        SELECT [VehicleId] FROM inserted
                        UNION
                        SELECT [VehicleId] FROM deleted
                    ) AS changes ON changes.[VehicleId] = v.[Id];
                END');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER [TR_ServiceHistories_MaintenanceInputs];");
            migrationBuilder.Sql("DROP TRIGGER [TR_VehicleOdometerHistories_MaintenanceInputs];");
            migrationBuilder.DropForeignKey(
                name: "FK_Vehicles_VehicleMaintenanceTemplates_MaintenanceTemplateId",
                table: "Vehicles");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehicles_VehicleTypes_VehicleTypeId",
                table: "Vehicles");

            migrationBuilder.DropTable(
                name: "VehicleMaintenanceOverrides");

            migrationBuilder.DropTable(
                name: "VehicleMaintenanceTemplateItems");

            migrationBuilder.DropTable(
                name: "VehicleServicePredictions");

            migrationBuilder.DropTable(
                name: "VehicleMaintenanceTemplates");

            migrationBuilder.DropTable(
                name: "VehicleTypes");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_MaintenanceTemplateId",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_VehicleTypeId",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "EngineVariant",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "MaintenanceCalculatedOn",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "MaintenanceCalculatedVersion",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "MaintenanceConfigurationRevision",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "MaintenanceInputVersion",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "MaintenanceTemplateId",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "OperatingProfile",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "VehicleTypeId",
                table: "Vehicles");
        }
    }
}
