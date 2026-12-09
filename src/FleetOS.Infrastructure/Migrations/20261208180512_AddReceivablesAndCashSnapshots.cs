using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReceivablesAndCashSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "IssuedAt",
                table: "Invoices",
                type: "datetime2",
                nullable: true);

            // Only backfill invoices with established issuance or allocation evidence.
            migrationBuilder.Sql("""
                UPDATE invoice
                SET [IssuedAt] = COALESCE(firstAllocation.[CreatedAt], invoice.[CreatedAt])
                FROM [Invoices] invoice
                OUTER APPLY (
                    SELECT MIN([CreatedAt]) AS [CreatedAt]
                    FROM [PaymentAllocations] allocation
                    WHERE allocation.[InvoiceId] = invoice.[Id]
                ) firstAllocation
                WHERE invoice.[Status] <> N'Cancelled'
                  AND (invoice.[Status] IN (N'Generated', N'PartiallyPaid', N'Paid')
                    OR firstAllocation.[CreatedAt] IS NOT NULL);
                """);

            migrationBuilder.CreateTable(
                name: "FleetCashForecastSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    From = table.Column<DateOnly>(type: "date", nullable: false),
                    AsOf = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Scenario = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PublishedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FleetCashForecastSnapshots", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FleetCashForecastSnapshots_AsOf",
                table: "FleetCashForecastSnapshots",
                column: "AsOf");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FleetCashForecastSnapshots");

            migrationBuilder.DropColumn(
                name: "IssuedAt",
                table: "Invoices");
        }
    }
}
