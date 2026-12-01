using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameVehicleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DriverAssignments_Trucks_TruckId",
                table: "DriverAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_EMIs_TruckLoans_TruckLoanId",
                table: "EMIs");

            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseForecasts_Trucks_TruckId",
                table: "ExpenseForecasts");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelAnalytics_Trucks_TruckId",
                table: "FuelAnalytics");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelEntries_TruckOdometerHistories_TruckOdometerHistoryId",
                table: "FuelEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelEntries_Trucks_TruckId",
                table: "FuelEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_MaintenancePredictions_Trucks_TruckId",
                table: "MaintenancePredictions");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceHistories_TruckOdometerHistories_TruckOdometerHistoryId",
                table: "ServiceHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceHistories_Trucks_TruckId",
                table: "ServiceHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_Trips_TruckOdometerHistories_EndOdometerHistoryId",
                table: "Trips");

            migrationBuilder.DropForeignKey(
                name: "FK_Trips_TruckOdometerHistories_StartOdometerHistoryId",
                table: "Trips");

            migrationBuilder.DropForeignKey(
                name: "FK_Trips_Trucks_TruckId",
                table: "Trips");

            migrationBuilder.DropForeignKey(
                name: "FK_TripVehicleAttachments_Trucks_VehicleId",
                table: "TripVehicleAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_TruckBreakdowns_Trips_TripId",
                table: "TruckBreakdowns");

            migrationBuilder.DropForeignKey(
                name: "FK_TruckBreakdowns_Trucks_TruckId",
                table: "TruckBreakdowns");

            migrationBuilder.DropForeignKey(
                name: "FK_TruckDocuments_Trucks_TruckId",
                table: "TruckDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_TruckLoans_Trucks_TruckId",
                table: "TruckLoans");

            migrationBuilder.DropForeignKey(
                name: "FK_TruckOdometerHistories_Trucks_TruckId",
                table: "TruckOdometerHistories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Trucks",
                table: "Trucks");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TruckOdometerHistories",
                table: "TruckOdometerHistories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TruckLoans",
                table: "TruckLoans");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TruckDocuments",
                table: "TruckDocuments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TruckBreakdowns",
                table: "TruckBreakdowns");

            migrationBuilder.RenameTable(
                name: "Trucks",
                newName: "Vehicles");

            migrationBuilder.RenameTable(
                name: "TruckOdometerHistories",
                newName: "VehicleOdometerHistories");

            migrationBuilder.RenameTable(
                name: "TruckLoans",
                newName: "VehicleLoans");

            migrationBuilder.RenameTable(
                name: "TruckDocuments",
                newName: "VehicleDocuments");

            migrationBuilder.RenameTable(
                name: "TruckBreakdowns",
                newName: "VehicleBreakdowns");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "Trips",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_Trips_TruckId",
                table: "Trips",
                newName: "IX_Trips_VehicleId");

            migrationBuilder.RenameColumn(
                name: "TruckOdometerHistoryId",
                table: "ServiceHistories",
                newName: "VehicleOdometerHistoryId");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "ServiceHistories",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_ServiceHistories_TruckOdometerHistoryId",
                table: "ServiceHistories",
                newName: "IX_ServiceHistories_VehicleOdometerHistoryId");

            migrationBuilder.RenameIndex(
                name: "IX_ServiceHistories_TruckId",
                table: "ServiceHistories",
                newName: "IX_ServiceHistories_VehicleId");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "MaintenancePredictions",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_MaintenancePredictions_TruckId_GeneratedAt",
                table: "MaintenancePredictions",
                newName: "IX_MaintenancePredictions_VehicleId_GeneratedAt");

            migrationBuilder.RenameColumn(
                name: "TruckOdometerHistoryId",
                table: "FuelEntries",
                newName: "VehicleOdometerHistoryId");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "FuelEntries",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_FuelEntries_TruckOdometerHistoryId",
                table: "FuelEntries",
                newName: "IX_FuelEntries_VehicleOdometerHistoryId");

            migrationBuilder.RenameIndex(
                name: "IX_FuelEntries_TruckId",
                table: "FuelEntries",
                newName: "IX_FuelEntries_VehicleId");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "FuelAnalytics",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_FuelAnalytics_TruckId_Year_Month",
                table: "FuelAnalytics",
                newName: "IX_FuelAnalytics_VehicleId_Year_Month");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "ExpenseForecasts",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_ExpenseForecasts_TruckId_ForecastYear_ForecastMonth",
                table: "ExpenseForecasts",
                newName: "IX_ExpenseForecasts_VehicleId_ForecastYear_ForecastMonth");

            migrationBuilder.RenameColumn(
                name: "TruckLoanId",
                table: "EMIs",
                newName: "VehicleLoanId");

            migrationBuilder.RenameIndex(
                name: "IX_EMIs_TruckLoanId_InstallmentNumber",
                table: "EMIs",
                newName: "IX_EMIs_VehicleLoanId_InstallmentNumber");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "DriverAssignments",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_DriverAssignments_TruckId",
                table: "DriverAssignments",
                newName: "IX_DriverAssignments_VehicleId");

            migrationBuilder.RenameColumn(
                name: "TruckStatus",
                table: "Vehicles",
                newName: "VehicleStatus");

            migrationBuilder.RenameColumn(
                name: "TruckNumber",
                table: "Vehicles",
                newName: "VehicleNumber");

            migrationBuilder.RenameColumn(
                name: "TruckCategory",
                table: "Vehicles",
                newName: "VehicleCategory");

            migrationBuilder.RenameIndex(
                name: "IX_Trucks_TruckNumber",
                table: "Vehicles",
                newName: "IX_Vehicles_VehicleNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Trucks_RegistrationNumber",
                table: "Vehicles",
                newName: "IX_Vehicles_RegistrationNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Trucks_EngineNumber",
                table: "Vehicles",
                newName: "IX_Vehicles_EngineNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Trucks_ChassisNumber",
                table: "Vehicles",
                newName: "IX_Vehicles_ChassisNumber");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "VehicleOdometerHistories",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_TruckOdometerHistories_TruckId_ReadingDate",
                table: "VehicleOdometerHistories",
                newName: "IX_VehicleOdometerHistories_VehicleId_ReadingDate");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "VehicleLoans",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_TruckLoans_TruckId",
                table: "VehicleLoans",
                newName: "IX_VehicleLoans_VehicleId");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "VehicleDocuments",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_TruckDocuments_TruckId",
                table: "VehicleDocuments",
                newName: "IX_VehicleDocuments_VehicleId");

            migrationBuilder.RenameColumn(
                name: "TruckId",
                table: "VehicleBreakdowns",
                newName: "VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_TruckBreakdowns_TruckId",
                table: "VehicleBreakdowns",
                newName: "IX_VehicleBreakdowns_VehicleId");

            migrationBuilder.RenameIndex(
                name: "IX_TruckBreakdowns_TripId",
                table: "VehicleBreakdowns",
                newName: "IX_VehicleBreakdowns_TripId");

            migrationBuilder.AlterColumn<string>(
                name: "VehicleType",
                table: "Vehicles",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Truck",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldDefaultValue: "Truck")
                .Annotation("Relational:DefaultConstraintName", "DF_Vehicles_VehicleType");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Vehicles",
                table: "Vehicles",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VehicleOdometerHistories",
                table: "VehicleOdometerHistories",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VehicleLoans",
                table: "VehicleLoans",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VehicleDocuments",
                table: "VehicleDocuments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VehicleBreakdowns",
                table: "VehicleBreakdowns",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverAssignments_Vehicles_VehicleId",
                table: "DriverAssignments",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EMIs_VehicleLoans_VehicleLoanId",
                table: "EMIs",
                column: "VehicleLoanId",
                principalTable: "VehicleLoans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseForecasts_Vehicles_VehicleId",
                table: "ExpenseForecasts",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuelAnalytics_Vehicles_VehicleId",
                table: "FuelAnalytics",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuelEntries_VehicleOdometerHistories_VehicleOdometerHistoryId",
                table: "FuelEntries",
                column: "VehicleOdometerHistoryId",
                principalTable: "VehicleOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuelEntries_Vehicles_VehicleId",
                table: "FuelEntries",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MaintenancePredictions_Vehicles_VehicleId",
                table: "MaintenancePredictions",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceHistories_VehicleOdometerHistories_VehicleOdometerHistoryId",
                table: "ServiceHistories",
                column: "VehicleOdometerHistoryId",
                principalTable: "VehicleOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceHistories_Vehicles_VehicleId",
                table: "ServiceHistories",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_VehicleOdometerHistories_EndOdometerHistoryId",
                table: "Trips",
                column: "EndOdometerHistoryId",
                principalTable: "VehicleOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_VehicleOdometerHistories_StartOdometerHistoryId",
                table: "Trips",
                column: "StartOdometerHistoryId",
                principalTable: "VehicleOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_Vehicles_VehicleId",
                table: "Trips",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TripVehicleAttachments_Vehicles_VehicleId",
                table: "TripVehicleAttachments",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VehicleBreakdowns_Trips_TripId",
                table: "VehicleBreakdowns",
                column: "TripId",
                principalTable: "Trips",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VehicleBreakdowns_Vehicles_VehicleId",
                table: "VehicleBreakdowns",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VehicleDocuments_Vehicles_VehicleId",
                table: "VehicleDocuments",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VehicleLoans_Vehicles_VehicleId",
                table: "VehicleLoans",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VehicleOdometerHistories_Vehicles_VehicleId",
                table: "VehicleOdometerHistories",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DriverAssignments_Vehicles_VehicleId",
                table: "DriverAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_EMIs_VehicleLoans_VehicleLoanId",
                table: "EMIs");

            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseForecasts_Vehicles_VehicleId",
                table: "ExpenseForecasts");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelAnalytics_Vehicles_VehicleId",
                table: "FuelAnalytics");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelEntries_VehicleOdometerHistories_VehicleOdometerHistoryId",
                table: "FuelEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelEntries_Vehicles_VehicleId",
                table: "FuelEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_MaintenancePredictions_Vehicles_VehicleId",
                table: "MaintenancePredictions");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceHistories_VehicleOdometerHistories_VehicleOdometerHistoryId",
                table: "ServiceHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceHistories_Vehicles_VehicleId",
                table: "ServiceHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_Trips_VehicleOdometerHistories_EndOdometerHistoryId",
                table: "Trips");

            migrationBuilder.DropForeignKey(
                name: "FK_Trips_VehicleOdometerHistories_StartOdometerHistoryId",
                table: "Trips");

            migrationBuilder.DropForeignKey(
                name: "FK_Trips_Vehicles_VehicleId",
                table: "Trips");

            migrationBuilder.DropForeignKey(
                name: "FK_TripVehicleAttachments_Vehicles_VehicleId",
                table: "TripVehicleAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_VehicleBreakdowns_Trips_TripId",
                table: "VehicleBreakdowns");

            migrationBuilder.DropForeignKey(
                name: "FK_VehicleBreakdowns_Vehicles_VehicleId",
                table: "VehicleBreakdowns");

            migrationBuilder.DropForeignKey(
                name: "FK_VehicleDocuments_Vehicles_VehicleId",
                table: "VehicleDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_VehicleLoans_Vehicles_VehicleId",
                table: "VehicleLoans");

            migrationBuilder.DropForeignKey(
                name: "FK_VehicleOdometerHistories_Vehicles_VehicleId",
                table: "VehicleOdometerHistories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Vehicles",
                table: "Vehicles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VehicleOdometerHistories",
                table: "VehicleOdometerHistories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VehicleLoans",
                table: "VehicleLoans");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VehicleDocuments",
                table: "VehicleDocuments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VehicleBreakdowns",
                table: "VehicleBreakdowns");

            migrationBuilder.RenameTable(
                name: "Vehicles",
                newName: "Trucks");

            migrationBuilder.RenameTable(
                name: "VehicleOdometerHistories",
                newName: "TruckOdometerHistories");

            migrationBuilder.RenameTable(
                name: "VehicleLoans",
                newName: "TruckLoans");

            migrationBuilder.RenameTable(
                name: "VehicleDocuments",
                newName: "TruckDocuments");

            migrationBuilder.RenameTable(
                name: "VehicleBreakdowns",
                newName: "TruckBreakdowns");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "Trips",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_Trips_VehicleId",
                table: "Trips",
                newName: "IX_Trips_TruckId");

            migrationBuilder.RenameColumn(
                name: "VehicleOdometerHistoryId",
                table: "ServiceHistories",
                newName: "TruckOdometerHistoryId");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "ServiceHistories",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_ServiceHistories_VehicleOdometerHistoryId",
                table: "ServiceHistories",
                newName: "IX_ServiceHistories_TruckOdometerHistoryId");

            migrationBuilder.RenameIndex(
                name: "IX_ServiceHistories_VehicleId",
                table: "ServiceHistories",
                newName: "IX_ServiceHistories_TruckId");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "MaintenancePredictions",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_MaintenancePredictions_VehicleId_GeneratedAt",
                table: "MaintenancePredictions",
                newName: "IX_MaintenancePredictions_TruckId_GeneratedAt");

            migrationBuilder.RenameColumn(
                name: "VehicleOdometerHistoryId",
                table: "FuelEntries",
                newName: "TruckOdometerHistoryId");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "FuelEntries",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_FuelEntries_VehicleOdometerHistoryId",
                table: "FuelEntries",
                newName: "IX_FuelEntries_TruckOdometerHistoryId");

            migrationBuilder.RenameIndex(
                name: "IX_FuelEntries_VehicleId",
                table: "FuelEntries",
                newName: "IX_FuelEntries_TruckId");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "FuelAnalytics",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_FuelAnalytics_VehicleId_Year_Month",
                table: "FuelAnalytics",
                newName: "IX_FuelAnalytics_TruckId_Year_Month");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "ExpenseForecasts",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_ExpenseForecasts_VehicleId_ForecastYear_ForecastMonth",
                table: "ExpenseForecasts",
                newName: "IX_ExpenseForecasts_TruckId_ForecastYear_ForecastMonth");

            migrationBuilder.RenameColumn(
                name: "VehicleLoanId",
                table: "EMIs",
                newName: "TruckLoanId");

            migrationBuilder.RenameIndex(
                name: "IX_EMIs_VehicleLoanId_InstallmentNumber",
                table: "EMIs",
                newName: "IX_EMIs_TruckLoanId_InstallmentNumber");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "DriverAssignments",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_DriverAssignments_VehicleId",
                table: "DriverAssignments",
                newName: "IX_DriverAssignments_TruckId");

            migrationBuilder.RenameColumn(
                name: "VehicleStatus",
                table: "Trucks",
                newName: "TruckStatus");

            migrationBuilder.RenameColumn(
                name: "VehicleNumber",
                table: "Trucks",
                newName: "TruckNumber");

            migrationBuilder.RenameColumn(
                name: "VehicleCategory",
                table: "Trucks",
                newName: "TruckCategory");

            migrationBuilder.RenameIndex(
                name: "IX_Vehicles_VehicleNumber",
                table: "Trucks",
                newName: "IX_Trucks_TruckNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Vehicles_RegistrationNumber",
                table: "Trucks",
                newName: "IX_Trucks_RegistrationNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Vehicles_EngineNumber",
                table: "Trucks",
                newName: "IX_Trucks_EngineNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Vehicles_ChassisNumber",
                table: "Trucks",
                newName: "IX_Trucks_ChassisNumber");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "TruckOdometerHistories",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_VehicleOdometerHistories_VehicleId_ReadingDate",
                table: "TruckOdometerHistories",
                newName: "IX_TruckOdometerHistories_TruckId_ReadingDate");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "TruckLoans",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_VehicleLoans_VehicleId",
                table: "TruckLoans",
                newName: "IX_TruckLoans_TruckId");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "TruckDocuments",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_VehicleDocuments_VehicleId",
                table: "TruckDocuments",
                newName: "IX_TruckDocuments_TruckId");

            migrationBuilder.RenameColumn(
                name: "VehicleId",
                table: "TruckBreakdowns",
                newName: "TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_VehicleBreakdowns_VehicleId",
                table: "TruckBreakdowns",
                newName: "IX_TruckBreakdowns_TruckId");

            migrationBuilder.RenameIndex(
                name: "IX_VehicleBreakdowns_TripId",
                table: "TruckBreakdowns",
                newName: "IX_TruckBreakdowns_TripId");

            migrationBuilder.AlterColumn<string>(
                name: "VehicleType",
                table: "Trucks",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Truck",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldDefaultValue: "Truck")
                .OldAnnotation("Relational:DefaultConstraintName", "DF_Vehicles_VehicleType");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Trucks",
                table: "Trucks",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TruckOdometerHistories",
                table: "TruckOdometerHistories",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TruckLoans",
                table: "TruckLoans",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TruckDocuments",
                table: "TruckDocuments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TruckBreakdowns",
                table: "TruckBreakdowns",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverAssignments_Trucks_TruckId",
                table: "DriverAssignments",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EMIs_TruckLoans_TruckLoanId",
                table: "EMIs",
                column: "TruckLoanId",
                principalTable: "TruckLoans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseForecasts_Trucks_TruckId",
                table: "ExpenseForecasts",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuelAnalytics_Trucks_TruckId",
                table: "FuelAnalytics",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuelEntries_TruckOdometerHistories_TruckOdometerHistoryId",
                table: "FuelEntries",
                column: "TruckOdometerHistoryId",
                principalTable: "TruckOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuelEntries_Trucks_TruckId",
                table: "FuelEntries",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MaintenancePredictions_Trucks_TruckId",
                table: "MaintenancePredictions",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceHistories_TruckOdometerHistories_TruckOdometerHistoryId",
                table: "ServiceHistories",
                column: "TruckOdometerHistoryId",
                principalTable: "TruckOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceHistories_Trucks_TruckId",
                table: "ServiceHistories",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_TruckOdometerHistories_EndOdometerHistoryId",
                table: "Trips",
                column: "EndOdometerHistoryId",
                principalTable: "TruckOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_TruckOdometerHistories_StartOdometerHistoryId",
                table: "Trips",
                column: "StartOdometerHistoryId",
                principalTable: "TruckOdometerHistories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_Trucks_TruckId",
                table: "Trips",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TripVehicleAttachments_Trucks_VehicleId",
                table: "TripVehicleAttachments",
                column: "VehicleId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TruckBreakdowns_Trips_TripId",
                table: "TruckBreakdowns",
                column: "TripId",
                principalTable: "Trips",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TruckBreakdowns_Trucks_TruckId",
                table: "TruckBreakdowns",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TruckDocuments_Trucks_TruckId",
                table: "TruckDocuments",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TruckLoans_Trucks_TruckId",
                table: "TruckLoans",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TruckOdometerHistories_Trucks_TruckId",
                table: "TruckOdometerHistories",
                column: "TruckId",
                principalTable: "Trucks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
