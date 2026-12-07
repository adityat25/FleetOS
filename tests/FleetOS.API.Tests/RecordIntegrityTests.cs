using System.Net;
using System.Text.Json;
using FleetOS.AI.Interfaces;
using FleetOS.Application.Authentication;
using FleetOS.BackgroundJobs.Services;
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
    public async Task RecordActivationPersistsAndProtectsVehiclesWithOpenTrips()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = await SignInAdminAsync(testHost);
            var now = DateTime.UtcNow;
            var fleet = CreateFleet(DateOnly.FromDateTime(now));
            await using (var db = testHost.CreateFleetContext())
            {
                AddFleet(db, fleet);
                await db.SaveChangesAsync();
            }

            var vehicles = "/api/record-activation/vehicles";
            var customers = "/api/record-activation/customers";
            using var deactivateVehicle = await SendAsync(client, HttpMethod.Put, $"{vehicles}/{fleet.Vehicle.Id}", new { active = false });
            using var deactivateCustomer = await SendAsync(client, HttpMethod.Put, $"{customers}/{fleet.Customer.Id}", new { active = false });
            Assert.Equal(HttpStatusCode.NoContent, deactivateVehicle.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, deactivateCustomer.StatusCode);

            var vehicleStates = await ReadJsonAsync(await client.GetAsync($"{vehicles}?ids={fleet.Vehicle.Id}&ids={fleet.OtherVehicle.Id}"));
            Assert.False(vehicleStates.EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == fleet.Vehicle.Id)
                .GetProperty("active").GetBoolean());
            Assert.True(vehicleStates.EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == fleet.OtherVehicle.Id)
                .GetProperty("active").GetBoolean());
            var customerStates = await ReadJsonAsync(await client.GetAsync($"{customers}?ids={fleet.Customer.Id}"));
            Assert.False(Assert.Single(customerStates.EnumerateArray()).GetProperty("active").GetBoolean());

            var vehicleRows = (await GetAsync(client, "/api/vehicles")).GetProperty("items");
            var inactiveVehicle = vehicleRows.EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == fleet.Vehicle.Id);
            Assert.False(inactiveVehicle.GetProperty("isActive").GetBoolean());
            Assert.Equal((int)VehicleStatusEnum.Available, inactiveVehicle.GetProperty("status").GetInt32());
            var customerRows = (await GetAsync(client, "/api/customers")).GetProperty("items");
            Assert.False(Assert.Single(customerRows.EnumerateArray()).GetProperty("isActive").GetBoolean());

            using var activateVehicle = await SendAsync(client, HttpMethod.Put, $"{vehicles}/{fleet.Vehicle.Id}", new { active = true });
            Assert.Equal(HttpStatusCode.NoContent, activateVehicle.StatusCode);
            await using (var db = testHost.CreateFleetContext())
            {
                var vehicle = await db.Vehicles.SingleAsync(row => row.Id == fleet.Vehicle.Id);
                Assert.True(vehicle.IsActive);
                Assert.Equal(VehicleStatusEnum.Available, vehicle.VehicleStatus);
                db.Trips.Add(PlanTrip(fleet, now));
                await db.SaveChangesAsync();
            }

            using var blocked = await SendAsync(client, HttpMethod.Put, $"{vehicles}/{fleet.Vehicle.Id}", new { active = false });
            Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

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
            var upcoming = new MaintenancePrediction(van.Id, now.AddDays(2), 70, "Service interval exceeded.", 500, null, now);
            var missingHistory = new MaintenancePrediction(urgent.Id, now, 90, "No service history available.", 0, null, now);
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

    [Fact]
    public async Task MaintenanceJobUsesFleetRecordsAndInvalidatesChangedInputs()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = await SignInAdminAsync(testHost);
            var now = DateTime.UtcNow;
            var van = NewVehicle("SERVICE-SCHEDULE");
            var other = NewVehicle("SERVICE-MISSING-MILEAGE");
            var serviceReading = new VehicleOdometerHistory(van.Id, now.AddDays(-10), 50_000,
                OdometerSourceTypeEnum.Service, null, null);
            var latest = new VehicleOdometerHistory(van.Id, now.AddDays(-2), 54_000,
                OdometerSourceTypeEnum.Manual, null, null);
            var otherReading = new VehicleOdometerHistory(other.Id, now.AddDays(-3), 40_000,
                OdometerSourceTypeEnum.Manual, null, null);
            var oldBreakdown = new VehicleBreakdown(van.Id, null, (BreakdownTypeEnum)1,
                now.AddMonths(-7), null, null, 0, 0, null, null);
            await using (var db = testHost.CreateFleetContext())
            {
                db.AddRange(van, other, serviceReading, latest, otherReading, oldBreakdown);
                await db.SaveChangesAsync();
            }

            const string services = "/api/servicehistories";
            object Service(Guid vehicleId, Guid? readingId, int? nextServiceKm) =>
                new { vehicleId, vehicleOdometerHistoryId = readingId, serviceDate = now.AddDays(-9), serviceType = 1, nextServiceKm };

            using var invalidCreate = await SendAsync(client, HttpMethod.Post, services, Service(van.Id, otherReading.Id, 56_000));
            Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);
            var service = await PostAsync(client, services, Service(van.Id, serviceReading.Id, 56_000));
            using var invalidEdit = await SendAsync(client, HttpMethod.Put,
                $"{services}/{service.GetProperty("data").GetGuid()}", Service(van.Id, otherReading.Id, 56_000));
            Assert.Equal(HttpStatusCode.BadRequest, invalidEdit.StatusCode);
            await PostAsync(client, services, Service(other.Id, null, null));

            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var worker = ActivatorUtilities.CreateInstance<MaintenancePredictionService>(scope.ServiceProvider);
                await worker.GeneratePredictionsAsync();
            }

            const string dashboard = "/api/dashboard/maintenance-predictions";
            var rows = (await GetAsync(client, dashboard)).GetProperty("items");
            var estimate = rows.EnumerateArray().Single(row => row.GetProperty("vehicleId").GetGuid() == van.Id);
            Assert.Equal(2_000, estimate.GetProperty("estimatedRemainingKm").GetInt32());
            Assert.Equal(latest.ReadingDate.Date.AddDays(4), estimate.GetProperty("predictedServiceDate").GetDateTime());
            Assert.Equal(90m, estimate.GetProperty("riskScore").GetDecimal());
            Assert.DoesNotContain("breakdown", estimate.GetProperty("predictionReason").GetString());
            Assert.False(estimate.GetProperty("isStale").GetBoolean());

            var missing = rows.EnumerateArray().Single(row => row.GetProperty("vehicleId").GetGuid() == other.Id);
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("riskScore").ValueKind);
            Assert.Contains("Insufficient data", missing.GetProperty("predictionReason").GetString());

            using var deleted = await SendAsync(client, HttpMethod.Delete, $"/api/vehicleodometers/{latest.Id}", null);
            Assert.True(deleted.IsSuccessStatusCode, await deleted.Content.ReadAsStringAsync());
            var refreshed = (await GetAsync(client, dashboard)).GetProperty("items");
            var stale = refreshed.EnumerateArray().Single(row => row.GetProperty("vehicleId").GetGuid() == van.Id);
            Assert.True(stale.GetProperty("isStale").GetBoolean());
            Assert.Equal(JsonValueKind.Null, stale.GetProperty("predictedServiceDate").ValueKind);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task CopilotGroundsMaintenanceAnswersAndRechecksFleetPermission()
    {
        var chat = new RecordingCopilot();
        await using var testHost = new FleetApiTestHost(chat: chat);
        try
        {
            using var client = await SignInAdminAsync(testHost);
            const string endpoint = "/api/ai/conversation";
            const string question = "Which vehicles need service next?";
            var now = DateTime.UtcNow;
            var vehicle = NewVehicle("COPILOT-VAN");
            var staleVehicle = NewVehicle("COPILOT-STALE");
            await using (var db = testHost.CreateFleetContext())
            {
                db.AddRange(vehicle, staleVehicle,
                    new MaintenancePrediction(vehicle.Id, now.Date.AddDays(2), 90, "Service due soon.", 300, null, now),
                    new MaintenancePrediction(staleVehicle.Id, now.Date, 100, "Legacy estimate.", 0, null));
                await db.SaveChangesAsync();
            }

            var dashboard = await GetAsync(client, "/api/dashboard/maintenance-predictions");
            var answer = await PostAsync(client, endpoint, new { question });
            Assert.Equal("COPILOT-VAN is due soon.", answer.GetProperty("answer").GetString());
            var source = Assert.Single(answer.GetProperty("maintenancePredictions").EnumerateArray());
            Assert.Equal(dashboard.GetProperty("items")[0].GetProperty("vehicleId").GetGuid(), source.GetProperty("vehicleId").GetGuid());
            Assert.Contains("COPILOT-VAN", chat.MaintenanceContext);
            Assert.DoesNotContain("COPILOT-STALE", chat.MaintenanceContext);

            await PostAsync(client, endpoint, new { question = "What about the first one?", recentQuestions = new[] { question } });
            Assert.Equal(question, Assert.Single(chat.RecentQuestions!));

            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var permissions = scope.ServiceProvider.GetRequiredService<StaffRolePermissions>();
                var admin = Assert.Single(await permissions.ListAsync(CancellationToken.None),
                    role => role.Name == FleetRoles.Admin);
                var keep = FleetPermissions.Configurable.Select(permission => permission.Key)
                    .Where(key => key != FleetPermissions.MaintenancePredictions && admin.Permissions.Contains(key))
                    .ToArray();
                var result = await permissions.UpdateAsync(admin.Id, keep, admin.Version!, CancellationToken.None);
                Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));
            }

            using var forbidden = await SendAsync(client, HttpMethod.Post, endpoint,
                new { question = "What about the first one?", recentQuestions = new[] { question } });
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            Assert.Equal(2, chat.CallCount);

            var general = await PostAsync(client, endpoint, new { question = "How does an odometer work?" });
            Assert.Empty(general.GetProperty("maintenancePredictions").EnumerateArray());
            Assert.Null(chat.MaintenanceContext);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    private sealed class RecordingCopilot : IChatService
    {
        public int CallCount { get; private set; }
        public string? MaintenanceContext { get; private set; }
        public IReadOnlyList<string>? RecentQuestions { get; private set; }

        public Task<string> AskAsync(string prompt, CancellationToken cancellationToken = default,
            IReadOnlyList<string>? recentQuestions = null, string? maintenanceContext = null)
        {
            CallCount++;
            RecentQuestions = recentQuestions;
            MaintenanceContext = maintenanceContext;
            return Task.FromResult("COPILOT-VAN is due soon.");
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
