using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixAllocationAndAssignmentIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentAllocations_PaymentId_InvoiceId",
                table: "PaymentAllocations");

            migrationBuilder.DropIndex(
                name: "IX_DriverAssignments_DriverId",
                table: "DriverAssignments");

            migrationBuilder.DropIndex(
                name: "IX_DriverAssignments_VehicleId",
                table: "DriverAssignments");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_PaymentId_InvoiceId",
                table: "PaymentAllocations",
                columns: new[] { "PaymentId", "InvoiceId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_DriverAssignments_DriverId",
                table: "DriverAssignments",
                column: "DriverId",
                unique: true,
                filter: "[IsCurrent] = 1 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_DriverAssignments_VehicleId",
                table: "DriverAssignments",
                column: "VehicleId",
                unique: true,
                filter: "[IsCurrent] = 1 AND [IsDeleted] = 0");

            migrationBuilder.Sql("""
                WITH AllocationTotals AS (
                    SELECT [InvoiceId], SUM(CASE WHEN [IsDeleted] = 0 THEN [AllocatedAmount] ELSE 0 END) AS [PaidAmount]
                    FROM [PaymentAllocations]
                    GROUP BY [InvoiceId]
                )
                UPDATE invoice
                SET [Status] = reconciled.[Status]
                FROM [Invoices] AS invoice
                INNER JOIN AllocationTotals AS totals ON totals.[InvoiceId] = invoice.[Id]
                CROSS APPLY (VALUES (CASE
                    WHEN totals.[PaidAmount] >= invoice.[TotalAmount] THEN N'Paid'
                    WHEN totals.[PaidAmount] > 0 THEN N'PartiallyPaid'
                    WHEN invoice.[DueDate] < CONVERT(date, SYSUTCDATETIME()) THEN N'Overdue'
                    ELSE N'Draft'
                END)) AS reconciled([Status])
                WHERE invoice.[IsDeleted] = 0
                  AND invoice.[Status] <> N'Cancelled'
                  AND invoice.[Status] <> reconciled.[Status];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [PaymentAllocations] GROUP BY [PaymentId], [InvoiceId] HAVING COUNT(*) > 1)
                   OR EXISTS (SELECT 1 FROM [DriverAssignments] WHERE [IsCurrent] = 1 GROUP BY [DriverId] HAVING COUNT(*) > 1)
                   OR EXISTS (SELECT 1 FROM [DriverAssignments] WHERE [IsCurrent] = 1 GROUP BY [VehicleId] HAVING COUNT(*) > 1)
                BEGIN
                    THROW 51000, 'Rollback would violate the previous unique indexes for allocations or assignments.', 1;
                END;
                """);

            migrationBuilder.DropIndex(
                name: "IX_PaymentAllocations_PaymentId_InvoiceId",
                table: "PaymentAllocations");

            migrationBuilder.DropIndex(
                name: "IX_DriverAssignments_DriverId",
                table: "DriverAssignments");

            migrationBuilder.DropIndex(
                name: "IX_DriverAssignments_VehicleId",
                table: "DriverAssignments");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_PaymentId_InvoiceId",
                table: "PaymentAllocations",
                columns: new[] { "PaymentId", "InvoiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DriverAssignments_DriverId",
                table: "DriverAssignments",
                column: "DriverId",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_DriverAssignments_VehicleId",
                table: "DriverAssignments",
                column: "VehicleId",
                unique: true,
                filter: "[IsCurrent] = 1");
        }
    }
}
