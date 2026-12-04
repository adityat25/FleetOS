using System.Net;
using System.Text.Json;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Authentication;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static FleetOS.API.Tests.AuthenticationTests;

namespace FleetOS.API.Tests;

public sealed class RecordIntegrityTests
{
    private const string PreviousMigration = "20261201182721_RenameVehicleSchema";

    [Fact]
    public async Task AllocationHistoryAndBalancesSurviveCorrectionsAfterUpgrade()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            var now = DateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var fleet = CreateFleet(today);
            var trip = PlanTrip(fleet, now);
            trip.StartTrip(null, now);
            trip.CompleteTrip(null, now.AddHours(1), 40, null, 1, 0);
            var invoice = new Invoice(trip.Id, fleet.Customer.Id, "INV-INTEGRITY", today, today.AddDays(30), 100, 0, null);
            var first = new Payment(fleet.Customer.Id, "PAY-FIRST", today, 60, PaymentModeEnum.Cash, null, null);
            var second = new Payment(fleet.Customer.Id, "PAY-SECOND", today, 40, PaymentModeEnum.Cash, null, null);
            var priorAllocation = new PaymentAllocation(second.Id, invoice.Id, 40, null);
            priorAllocation.SoftDelete();

            await using (var db = testHost.CreateFleetContext())
            {
                await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
                AddFleet(db, fleet);
                db.AddRange(trip, invoice, first, second,
                    new PaymentAllocation(first.Id, invoice.Id, 60, null), priorAllocation);
                await db.SaveChangesAsync();
            }

            using var client = await SignInAdminAsync(testHost);
            var invoicePath = $"/api/invoices/{invoice.Id}";
            var afterUpgrade = await GetAsync(client, invoicePath);
            Assert.Equal((int)InvoiceStatusEnum.PartiallyPaid, afterUpgrade.GetProperty("status").GetInt32());
            Assert.Equal(first.PaymentNumber, Assert.Single(afterUpgrade.GetProperty("paymentAllocations").EnumerateArray())
                .GetProperty("paymentNumber").GetString());

            var payments = (await GetAsync(client, "/api/payments")).GetProperty("items").EnumerateArray().ToArray();
            var firstOnList = payments.Single(payment => payment.GetProperty("id").GetGuid() == first.Id);
            var firstDetail = await GetAsync(client, $"/api/payments/{first.Id}");
            Assert.Equal(today, DateOnly.FromDateTime(firstDetail.GetProperty("paymentDate").GetDateTime()));
            Assert.Equal(60m, firstOnList.GetProperty("allocatedAmount").GetDecimal());
            Assert.Equal(60m, firstDetail.GetProperty("allocatedAmount").GetDecimal());
            Assert.Equal(0m, firstDetail.GetProperty("unallocatedAmount").GetDecimal());

            var invoiceOnList = Assert.Single((await GetAsync(client, "/api/invoices")).GetProperty("items").EnumerateArray());
            Assert.Equal(40m, invoiceOnList.GetProperty("outstandingAmount").GetDecimal());
            Assert.Equal(40m, afterUpgrade.GetProperty("outstandingAmount").GetDecimal());

            using var invalidEdit = await SendAsync(client, HttpMethod.Put, invoicePath,
                new { dueDate = today.AddDays(30), freightAmount = 50, gstAmount = 0 });
            Assert.Equal(HttpStatusCode.BadRequest, invalidEdit.StatusCode);

            var payload = new { paymentId = second.Id, invoiceId = invoice.Id, allocatedAmount = 40 };
            var allocationId = (await PostAsync(client, "/api/paymentallocations", payload)).GetProperty("data").GetGuid();
            Assert.NotEqual(priorAllocation.Id, allocationId);
            Assert.Equal((int)InvoiceStatusEnum.Paid, (await GetAsync(client, invoicePath)).GetProperty("status").GetInt32());

            using var delete = await SendAsync(client, HttpMethod.Delete, $"/api/paymentallocations/{allocationId}", null);
            Assert.True(delete.IsSuccessStatusCode, await delete.Content.ReadAsStringAsync());
            var afterDeletion = await GetAsync(client, invoicePath);
            Assert.Equal((int)InvoiceStatusEnum.PartiallyPaid, afterDeletion.GetProperty("status").GetInt32());
            Assert.Equal(60m, afterDeletion.GetProperty("paidAmount").GetDecimal());
            Assert.Equal(40m, afterDeletion.GetProperty("outstandingAmount").GetDecimal());

            var attempts = await Task.WhenAll(
                SendAsync(client, HttpMethod.Post, "/api/paymentallocations", payload),
                SendAsync(client, HttpMethod.Post, "/api/paymentallocations", payload));
            using var firstAttempt = attempts[0];
            using var secondAttempt = attempts[1];
            Assert.Single(attempts, response => response.IsSuccessStatusCode);
            Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.BadRequest);

            await using var upgraded = testHost.CreateFleetContext();
            var history = await upgraded.PaymentAllocations.IgnoreQueryFilters()
                .Where(row => row.PaymentId == second.Id && row.InvoiceId == invoice.Id).ToListAsync();
            Assert.Equal(3, history.Count);
            Assert.Single(history, row => !row.IsDeleted);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task ReassignmentAndTripReadingsRespectActiveRecordsAndVehicleOwnership()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            var now = DateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var fleet = CreateFleet(today);
            var trip = PlanTrip(fleet, now);
            var priorAssignment = new DriverAssignment(fleet.Driver.Id, fleet.Vehicle.Id, now, null);
            priorAssignment.SoftDelete();
            var reading = new VehicleOdometerHistory(fleet.Vehicle.Id, now, 100, OdometerSourceTypeEnum.Manual, null, null);
            var otherReading = new VehicleOdometerHistory(fleet.OtherVehicle.Id, now, 500, OdometerSourceTypeEnum.Manual, null, null);

            await using (var db = testHost.CreateFleetContext())
            {
                await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
                AddFleet(db, fleet);
                db.AddRange(priorAssignment, trip, reading, otherReading);
                await db.SaveChangesAsync();
            }

            using var client = await SignInAdminAsync(testHost);
            var assignmentRequest = new { driverId = fleet.Driver.Id, vehicleId = fleet.Vehicle.Id, assignedDate = now };
            var assigned = (await PostAsync(client, "/api/driverassignments", assignmentRequest)).GetProperty("data").GetGuid();
            using var removed = await SendAsync(client, HttpMethod.Delete, $"/api/driverassignments/{assigned}", null);
            Assert.True(removed.IsSuccessStatusCode, await removed.Content.ReadAsStringAsync());
            var replacement = (await PostAsync(client, "/api/driverassignments", assignmentRequest)).GetProperty("data").GetGuid();
            Assert.NotEqual(assigned, replacement);
            Assert.NotEqual(priorAssignment.Id, replacement);

            var readings = await GetAsync(client, $"/api/vehicleodometers?vehicleId={fleet.Vehicle.Id}&pageSize=1");
            Assert.Equal(1, readings.GetProperty("totalRecords").GetInt32());
            Assert.Equal(reading.Id, Assert.Single(readings.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
            Assert.Equal(2, (await GetAsync(client, "/api/vehicleodometers")).GetProperty("totalRecords").GetInt32());

            var tripPath = $"/api/trips/{trip.Id}";
            using var invalidStart = await SendAsync(client, HttpMethod.Post, tripPath + "/start",
                new { startOdometerHistoryId = otherReading.Id, actualStartDate = now });
            Assert.Equal(HttpStatusCode.BadRequest, invalidStart.StatusCode);
            Assert.Equal((int)TripStatusEnum.Planned, (await GetAsync(client, tripPath)).GetProperty("tripStatus").GetInt32());

            await PostAsync(client, tripPath + "/start", new { startOdometerHistoryId = reading.Id, actualStartDate = now });
            var end = new { actualEndDate = now.AddHours(1), actualDistanceKm = 40, actualTravelHours = 1 };
            using var invalidEnd = await SendAsync(client, HttpMethod.Post, tripPath + "/complete", new
            {
                endOdometerHistoryId = otherReading.Id, end.actualEndDate, end.actualDistanceKm, end.actualTravelHours
            });
            Assert.Equal(HttpStatusCode.BadRequest, invalidEnd.StatusCode);
            Assert.Equal((int)TripStatusEnum.InTransit, (await GetAsync(client, tripPath)).GetProperty("tripStatus").GetInt32());
            await PostAsync(client, tripPath + "/complete", new
            {
                endOdometerHistoryId = reading.Id, end.actualEndDate, end.actualDistanceKm, end.actualTravelHours
            });
            Assert.Equal((int)TripStatusEnum.Completed, (await GetAsync(client, tripPath)).GetProperty("tripStatus").GetInt32());

            var documentId = (await PostAsync(client, "/api/driverdocuments", new
            {
                driverId = fleet.Driver.Id, documentType = DriverDocumentTypeEnum.DrivingLicense,
                documentNumber = "INTEGRITY-LICENSE", issueDate = today, expiryDate = today.AddYears(1),
                documentFilePath = "/fixtures/license.pdf"
            })).GetProperty("data").GetGuid();
            Assert.Equal("/fixtures/license.pdf",
                (await GetAsync(client, $"/api/driverdocuments/{documentId}")).GetProperty("documentFilePath").GetString());
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task AdminOverviewPagesLatestMaintenancePredictionsByRisk()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = await SignInAdminAsync(testHost);
            const string endpoint = "/api/dashboard/maintenance-predictions";
            var empty = await GetAsync(client, endpoint);
            Assert.Empty(empty.GetProperty("items").EnumerateArray());
            using var invalid = await client.GetAsync($"{endpoint}?pageSize=0");
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

            var now = DateTime.UtcNow;
            var van = NewVehicle("MAINTENANCE-VAN");
            var urgent = NewVehicle("MAINTENANCE-URGENT");
            var deletedVehicle = NewVehicle("MAINTENANCE-DELETED");
            deletedVehicle.SoftDelete();

            var older = new MaintenancePrediction(van.Id, now, 99, "Older prediction", 0, null);
            var upcoming = new MaintenancePrediction(van.Id, now.AddDays(2), 70, "Service interval exceeded.", 500, null);
            var missingHistory = new MaintenancePrediction(urgent.Id, now, 90, "No service history available.", 0, null);
            var deletedPrediction = new MaintenancePrediction(van.Id, now, 100, "Deleted prediction", 0, null);
            deletedPrediction.SoftDelete();

            await using (var db = testHost.CreateFleetContext())
            {
                db.AddRange(van, urgent, deletedVehicle, older, upcoming, missingHistory, deletedPrediction,
                    new MaintenancePrediction(deletedVehicle.Id, now, 100, "Deleted vehicle", 0, null));
                db.Entry(older).Property(prediction => prediction.GeneratedAt).CurrentValue = now.AddDays(-2);
                db.Entry(deletedPrediction).Property(prediction => prediction.GeneratedAt).CurrentValue = now.AddDays(1);
                await db.SaveChangesAsync();
            }

            var first = await GetAsync(client, $"{endpoint}?pageNumber=1&pageSize=1");
            Assert.Equal(2, first.GetProperty("totalRecords").GetInt32());
            var firstRow = Assert.Single(first.GetProperty("items").EnumerateArray());
            Assert.Equal(urgent.Id, firstRow.GetProperty("vehicleId").GetGuid());
            Assert.Equal(90m, firstRow.GetProperty("riskScore").GetDecimal());
            Assert.Equal("No service history available.", firstRow.GetProperty("predictionReason").GetString());

            var second = await GetAsync(client, $"{endpoint}?pageNumber=2&pageSize=1");
            var secondRow = Assert.Single(second.GetProperty("items").EnumerateArray());
            Assert.Equal(van.Id, secondRow.GetProperty("vehicleId").GetGuid());
            Assert.Equal("MAINTENANCE-VAN", secondRow.GetProperty("vehicleNumber").GetString());
            Assert.Equal("Service due within 1,000 km.", secondRow.GetProperty("predictionReason").GetString());
            Assert.Equal(500, secondRow.GetProperty("estimatedRemainingKm").GetInt32());
            Assert.Equal(upcoming.PredictedServiceDate, secondRow.GetProperty("predictedServiceDate").GetDateTime());
            Assert.Equal(upcoming.GeneratedAt, secondRow.GetProperty("generatedAt").GetDateTime());
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    private static FleetRecords CreateFleet(DateOnly today) => new(
        new Customer("C-INTEGRITY", "Integrity Customer", CustomerTypeEnum.Company),
        new Driver("D-INTEGRITY", "Integrity Driver", "5550100", today, 0),
        NewVehicle("INTEGRITY-VAN"), NewVehicle("INTEGRITY-OTHER"));

    private static Vehicle NewVehicle(string number) => new(new VehicleDetails(
        VehicleTypeEnum.Van, VehicleOwnershipTypeEnum.Owned, number, null, null, null,
        "Test", "Van", 2024, FuelTypeEnum.Electric, null, null, null, null, 0));

    private static void AddFleet(FleetDbContext db, FleetRecords fleet) =>
        db.AddRange(fleet.Customer, fleet.Driver, fleet.Vehicle, fleet.OtherVehicle);

    private static Trip PlanTrip(FleetRecords fleet, DateTime now) => new(
        "TRIP-INTEGRITY", fleet.Customer.Id, fleet.Vehicle.Id, fleet.Driver.Id, null, "Origin", "Destination",
        now, 100, null, null, TripTypeEnum.OneWay);

    private static async Task<HttpClient> SignInAdminAsync(FleetApiTestHost testHost)
    {
        const string email = "integrity-admin@example.test";
        const string password = "Fleet-Integrity!2026";
        var client = testHost.CreateHttpsClient();
        await using var scope = testHost.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<StaffAccounts>()
            .BootstrapAdminAsync(email, password, CancellationToken.None);
        Assert.True(result.Succeeded);
        await LoginAsync(client, email, password);
        return client;
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string endpoint) =>
        (await ReadJsonAsync(await client.GetAsync(endpoint))).GetProperty("data");

    private static async Task<JsonElement> PostAsync(HttpClient client, string endpoint, object payload)
    {
        using var response = await SendAsync(client, HttpMethod.Post, endpoint, payload);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await ReadJsonAsync(response);
    }

    private sealed record FleetRecords(Customer Customer, Driver Driver, Vehicle Vehicle, Vehicle OtherVehicle);
}
