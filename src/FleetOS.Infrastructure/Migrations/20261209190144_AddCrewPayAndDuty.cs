using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrewPayAndDuty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DefaultRole",
                table: "VehicleCrewMembers",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE member
                SET DefaultRole = latest.Role
                FROM dbo.VehicleCrewMembers AS member
                CROSS APPLY (
                    SELECT TOP (1) assignment.Role
                    FROM dbo.VehicleCrewAssignments AS assignment
                    WHERE assignment.CrewMemberId = member.Id AND assignment.IsDeleted = 0
                    ORDER BY assignment.AssignedOn DESC, assignment.CreatedAt DESC, assignment.Id DESC
                ) AS latest
                WHERE member.DefaultRole IS NULL;
                """);

            migrationBuilder.CreateTable(
                name: "TripCrewMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TripId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrewMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PerTripPay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TripCrewMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TripCrewMembers_Trips_TripId",
                        column: x => x.TripId,
                        principalTable: "Trips",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TripCrewMembers_VehicleCrewMembers_CrewMemberId",
                        column: x => x.CrewMemberId,
                        principalTable: "VehicleCrewMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VehicleCrewPayRates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrewMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    PayBasis = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleCrewPayRates", x => x.Id);
                    table.CheckConstraint("CK_VehicleCrewPayRates_Amount", "[Amount] >= 0");
                    table.CheckConstraint("CK_VehicleCrewPayRates_Basis", "[PayBasis] IN (N'Daily', N'PerTrip', N'Monthly')");
                    table.ForeignKey(
                        name: "FK_VehicleCrewPayRates_VehicleCrewMembers_CrewMemberId",
                        column: x => x.CrewMemberId,
                        principalTable: "VehicleCrewMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VehicleCrewDuties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrewMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayRateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DutyOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleCrewDuties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehicleCrewDuties_VehicleCrewMembers_CrewMemberId",
                        column: x => x.CrewMemberId,
                        principalTable: "VehicleCrewMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehicleCrewDuties_VehicleCrewPayRates_PayRateId",
                        column: x => x.PayRateId,
                        principalTable: "VehicleCrewPayRates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehicleCrewDuties_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_VehicleCrewMembers_DefaultRole",
                table: "VehicleCrewMembers",
                sql: "[DefaultRole] IN (N'Conductor', N'Cleaner')");

            migrationBuilder.CreateIndex(
                name: "IX_TripCrewMembers_CrewMemberId",
                table: "TripCrewMembers",
                column: "CrewMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_TripCrewMembers_TripId_CrewMemberId",
                table: "TripCrewMembers",
                columns: new[] { "TripId", "CrewMemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCrewDuties_CrewMemberId_DutyOn",
                table: "VehicleCrewDuties",
                columns: new[] { "CrewMemberId", "DutyOn" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCrewDuties_PayRateId",
                table: "VehicleCrewDuties",
                column: "PayRateId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCrewDuties_VehicleId_DutyOn",
                table: "VehicleCrewDuties",
                columns: new[] { "VehicleId", "DutyOn" });

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCrewPayRates_CrewMemberId_EffectiveFrom",
                table: "VehicleCrewPayRates",
                columns: new[] { "CrewMemberId", "EffectiveFrom" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TripCrewMembers");

            migrationBuilder.DropTable(
                name: "VehicleCrewDuties");

            migrationBuilder.DropTable(
                name: "VehicleCrewPayRates");

            migrationBuilder.DropCheckConstraint(
                name: "CK_VehicleCrewMembers_DefaultRole",
                table: "VehicleCrewMembers");

            migrationBuilder.DropColumn(
                name: "DefaultRole",
                table: "VehicleCrewMembers");
        }
    }
}
