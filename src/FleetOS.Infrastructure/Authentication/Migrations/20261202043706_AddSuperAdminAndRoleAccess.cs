using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FleetOS.Infrastructure.Authentication.Migrations
{
    /// <inheritdoc />
    public partial class AddSuperAdminAndRoleAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StaffRoleAccess",
                schema: "auth",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Grants = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffRoleAccess", x => x.RoleId);
                    table.ForeignKey(
                        name: "FK_StaffRoleAccess_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "auth",
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "auth",
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[] { new Guid("33161ca0-db27-4e43-b7e6-0991f5bb7c61"), "33161ca0-db27-4e43-b7e6-0991f5bb7c61", "SuperAdmin", "SUPERADMIN" });

            migrationBuilder.InsertData(
                schema: "auth",
                table: "StaffRoleAccess",
                columns: new[] { "RoleId", "Grants" },
                values: new object[,]
                {
                    { new Guid("606d9008-1860-4bc3-9ab6-c5c45dfa9920"), 127 },
                    { new Guid("a1b49403-e713-4eee-aadd-d6a956c592b2"), 1 },
                    { new Guid("e7351b71-e2a3-48e2-a87a-b01b1c46d109"), 7 },
                    { new Guid("ea89b383-71fe-4705-93fb-b44c323b6508"), 12 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffRoleAccess",
                schema: "auth");

            migrationBuilder.DeleteData(
                schema: "auth",
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: new Guid("33161ca0-db27-4e43-b7e6-0991f5bb7c61"));
        }
    }
}
