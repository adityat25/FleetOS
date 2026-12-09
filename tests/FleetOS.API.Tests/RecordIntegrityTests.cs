using System.Net;
using System.Text.Json;
using FleetOS.AI.Interfaces;
using FleetOS.Application.Authentication;
using FleetOS.Application.Features.Vehicles.Interfaces;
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
using FleetRoute = FleetOS.Domain.Entities.Shared.Route;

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
            var route = new FleetRoute("R-INTEGRITY", "Origin", "Destination", 25);
            await using (var db = testHost.CreateFleetContext())
            {
                AddFleet(db, fleet);
                db.Routes.Add(route);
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

            var available = (await GetAsync(client, "/api/vehicles?available=true")).GetProperty("items");
            Assert.Equal(fleet.OtherVehicle.Id, Assert.Single(available.EnumerateArray()).GetProperty("id").GetGuid());
            var status = await GetAsync(client, "/api/dashboard/vehicle-status");
            Assert.Contains(status.EnumerateArray(), row => row.GetProperty("status").GetString() == "Inactive");

            var booking = new
            {
                customerId = fleet.Customer.Id, vehicleId = fleet.OtherVehicle.Id, driverId = fleet.Driver.Id,
                routeId = route.Id, sourceLocation = "Origin", destinationLocation = "Destination",
                bookingDate = now, freightAmount = 100, tripType = 1
            };
            using var archivedCustomer = await SendAsync(client, HttpMethod.Post, "/api/trips", booking);
            Assert.Equal(HttpStatusCode.BadRequest, archivedCustomer.StatusCode);
            Assert.Contains("active customer", await archivedCustomer.Content.ReadAsStringAsync());
            using var restoreCustomer = await SendAsync(client, HttpMethod.Put, $"{customers}/{fleet.Customer.Id}", new { active = true });
            Assert.Equal(HttpStatusCode.NoContent, restoreCustomer.StatusCode);
            using var archiveRoute = await SendAsync(client, HttpMethod.Put, $"/api/record-activation/routes/{route.Id}", new { active = false });
            Assert.Equal(HttpStatusCode.NoContent, archiveRoute.StatusCode);
            using var archivedRoute = await SendAsync(client, HttpMethod.Post, "/api/trips", booking);
            Assert.Equal(HttpStatusCode.BadRequest, archivedRoute.StatusCode);
            Assert.Contains("active route", await archivedRoute.Content.ReadAsStringAsync());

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
    public async Task DeleteProtectsLinkedRecordsAndIgnoresDeletedDependents()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = await SignInAdminAsync(testHost);
            var now = DateTime.UtcNow;
            var fleet = CreateFleet(DateOnly.FromDateTime(now));
            var route = new FleetRoute("R-REFERENCES", "Origin", "Destination", 25);
            var reading = new VehicleOdometerHistory(fleet.OtherVehicle.Id, now.AddDays(-2), 10000,
                OdometerSourceTypeEnum.Service, null, null);
            var service = new ServiceHistory(fleet.OtherVehicle.Id, reading.Id, now.AddDays(-1), ServiceTypeEnum.OilChange,
                null, null, 0, null, null, null, null);
            await using (var db = testHost.CreateFleetContext())
            {
                AddFleet(db, fleet);
                db.AddRange(route, reading, service);
                await db.SaveChangesAsync();
            }

            async Task AssertLinked(string endpoint, string dependency)
            {
                using var blocked = await SendAsync(client, HttpMethod.Delete, endpoint, null);
                Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
                Assert.Contains(dependency, await blocked.Content.ReadAsStringAsync());
                using var retained = await client.GetAsync(endpoint);
                Assert.Equal(HttpStatusCode.OK, retained.StatusCode);
            }

            using var unsupported = await SendAsync(client, HttpMethod.Put,
                $"/api/record-activation/servicehistories/{service.Id}", new { active = false });
            Assert.Equal(HttpStatusCode.NotFound, unsupported.StatusCode);
            await AssertLinked($"/api/vehicleodometers/{reading.Id}", "service history");
            await AssertLinked($"/api/vehicles/{fleet.OtherVehicle.Id}", "linked");

            var created = await PostAsync(client, "/api/trips", new
            {
                customerId = fleet.Customer.Id, vehicleId = fleet.Vehicle.Id, driverId = fleet.Driver.Id,
                routeId = route.Id, sourceLocation = "Origin", destinationLocation = "Destination",
                bookingDate = now, freightAmount = 100, tripType = 1
            });
            var tripId = created.GetProperty("data").GetProperty("id").GetGuid();
            var expense = new TripExpense(tripId, TripExpenseTypeEnum.Toll, now, 25, null, null);
            await using (var db = testHost.CreateFleetContext())
            {
                db.TripExpenses.Add(expense);
                await db.SaveChangesAsync();
            }

            await AssertLinked($"/api/customers/{fleet.Customer.Id}", "trip");
            await AssertLinked($"/api/routes/{route.Id}", "trip");
            await AssertLinked($"/api/drivers/{fleet.Driver.Id}", "trip");
            await AssertLinked($"/api/trips/{tripId}", "trip expense");

            foreach (var path in new[]
            {
                $"/api/servicehistories/{service.Id}", $"/api/vehicleodometers/{reading.Id}",
                $"/api/tripexpenses/{expense.Id}", $"/api/trips/{tripId}",
                $"/api/routes/{route.Id}", $"/api/customers/{fleet.Customer.Id}", $"/api/drivers/{fleet.Driver.Id}"
            })
            {
                using var deleted = await SendAsync(client, HttpMethod.Delete, path, null);
                Assert.True(deleted.IsSuccessStatusCode, await deleted.Content.ReadAsStringAsync());
            }

            await using var history = testHost.CreateFleetContext();
            Assert.True(await history.TripPricingSnapshots.AnyAsync(row => row.TripId == tripId));
            Assert.True(await history.TripStatusHistories.AnyAsync(row => row.TripId == tripId));
            Assert.False(await history.Trips.AnyAsync(row => row.Id == tripId));
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task ConcurrentLinkAndDeleteCannotLeaveServicePointingToDeletedOdometer()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = await SignInAdminAsync(testHost);
            var now = DateTime.UtcNow;
            var vehicle = NewVehicle("REFERENCE-RACE");
            var reading = new VehicleOdometerHistory(vehicle.Id, now.AddDays(-2), 10000,
                OdometerSourceTypeEnum.Service, null, null);
            await using (var db = testHost.CreateFleetContext())
            {
                db.AddRange(vehicle, reading);
                await db.SaveChangesAsync();
            }

            var requests = await Task.WhenAll(
                SendAsync(client, HttpMethod.Delete, $"/api/vehicleodometers/{reading.Id}", null),
                SendAsync(client, HttpMethod.Post, "/api/servicehistories", new
                {
                    vehicleId = vehicle.Id, vehicleOdometerHistoryId = reading.Id,
                    serviceDate = now.AddDays(-1), serviceType = (int)ServiceTypeEnum.OilChange
                }));
            using var deletion = requests[0];
            using var insertion = requests[1];
            Assert.Single(requests, response => response.IsSuccessStatusCode);

            await using var verification = testHost.CreateFleetContext();
            Assert.Equal(insertion.IsSuccessStatusCode,
                await verification.ServiceHistories.AnyAsync(row => row.VehicleOdometerHistoryId == reading.Id));
            Assert.Equal(!deletion.IsSuccessStatusCode,
                await verification.VehicleOdometerHistories.AnyAsync(row => row.Id == reading.Id));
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
                await AddLegacyFleetAsync(db, fleet);
                db.AddRange(trip, first, second);
                await db.SaveChangesAsync();
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO [Invoices] ([Id], [TripId], [CustomerId], [InvoiceNumber], [InvoiceDate], [DueDate],
                        [FreightAmount], [GSTAmount], [TotalAmount], [Status], [IsActive], [IsDeleted], [CreatedAt])
                    VALUES ({invoice.Id}, {trip.Id}, {fleet.Customer.Id}, {invoice.InvoiceNumber}, {invoice.InvoiceDate},
                        {invoice.DueDate}, {invoice.FreightAmount}, {invoice.GSTAmount}, {invoice.TotalAmount},
                        {invoice.Status.ToString()}, {true}, {false}, {invoice.CreatedAt});
                    """);
                db.AddRange(new PaymentAllocation(first.Id, invoice.Id, 60, null), priorAllocation);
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
                await AddLegacyFleetAsync(db, fleet);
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

    [Fact]
    public async Task ScheduledMaintenanceUsesIndependentThresholdsAndInvalidatesDeletedInputs()
    {
        var chat = new RecordingCopilot();
        await using var testHost = new FleetApiTestHost(
            new Dictionary<string, string?> { ["Fleet:UseScheduledMaintenance"] = "true" }, chat: chat);
        try
        {
            using var client = await SignInAdminAsync(testHost);
            var vehicle = NewVehicle("SCHEDULE-VAN");
            var now = DateTime.UtcNow;
            var baseline = new VehicleOdometerHistory(vehicle.Id, now.AddDays(-10), 80_000,
                OdometerSourceTypeEnum.Service, null, null);
            var current = new VehicleOdometerHistory(vehicle.Id, now.AddDays(-1), 88_000,
                OdometerSourceTypeEnum.Manual, null, null);
            var service = new ServiceHistory(vehicle.Id, baseline.Id, baseline.ReadingDate, ServiceTypeEnum.OilChange,
                null, null, 0, null, 89_000, null, null);
            await using (var db = testHost.CreateFleetContext())
            {
                db.AddRange(vehicle, baseline, current, service);
                await db.SaveChangesAsync();
            }

            const string endpoint = "/api/vehicle-maintenance";
            var vehiclePath = $"{endpoint}/{vehicle.Id}";
            var types = await ReadJsonAsync(await client.GetAsync(endpoint + "/types"));
            Assert.Equal(7, types.GetArrayLength());
            var created = await PostAsync(client, endpoint + "/templates", new
            {
                vehicleTypeId = 2,
                manufacturer = "Test",
                model = "Van",
                sourceReference = "Verified schedule example",
                items = new[]
                {
                    new { serviceType = 3, intervalKm = 10000, intervalMonths = 12 },
                    new { serviceType = 5, intervalKm = 15000, intervalMonths = 18 }
                }
            });
            var templateId = created.GetProperty("data").GetGuid();
            var template = Assert.Single((await ReadJsonAsync(await client.GetAsync(endpoint + "/templates"))).EnumerateArray());
            await PostAsync(client, $"{endpoint}/templates/{templateId}/publish",
                new { revision = template.GetProperty("revision").GetGuid() });
            var configuration = await ReadJsonAsync(await client.GetAsync(vehiclePath + "/configuration"));
            using (var assignment = await SendAsync(client, HttpMethod.Put, vehiclePath + "/assignment",
                new { revision = configuration.GetProperty("revision").GetGuid(), templateId }))
                Assert.True(assignment.IsSuccessStatusCode, await assignment.Content.ReadAsStringAsync());

            configuration = await ReadJsonAsync(await client.GetAsync(vehiclePath + "/configuration"));
            using (var change = await SendAsync(client, HttpMethod.Put, vehiclePath + "/overrides/3",
                new { revision = configuration.GetProperty("revision").GetGuid(), intervalMonths = 6, reason = "Fleet policy" }))
                Assert.True(change.IsSuccessStatusCode, await change.Content.ReadAsStringAsync());
            await using (var scope = testHost.Services.CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<IMaintenanceScheduleService>()
                    .RefreshAsync(true, CancellationToken.None);

            var result = await ReadJsonAsync(await client.GetAsync(vehiclePath + "/status"));
            var rows = result.GetProperty("services").EnumerateArray().ToArray();
            var oil = Assert.Single(rows, row => row.GetProperty("serviceType").GetInt32() == 3);
            Assert.Equal(89000, oil.GetProperty("targetOdometerKm").GetInt64());
            Assert.Equal(1000, oil.GetProperty("remainingKm").GetInt64());
            Assert.Equal("Workshop", oil.GetProperty("odometerSource").GetString());
            Assert.Equal("Override", oil.GetProperty("dateSource").GetString());
            Assert.Equal("Missing data", Assert.Single(rows, row => row.GetProperty("serviceType").GetInt32() == 5)
                .GetProperty("status").GetString());

            var overview = await ReadJsonAsync(await client.GetAsync(endpoint + "/overview"));
            Assert.Equal(vehicle.Id, Assert.Single(overview.EnumerateArray()).GetProperty("vehicleId").GetGuid());
            var answer = await PostAsync(client, "/api/ai/conversation",
                new { question = "What is the next service for \"SCHEDULE-VAN\"?" });
            Assert.Equal(2, answer.GetProperty("scheduledMaintenance").GetArrayLength());

            await using (var db = testHost.CreateFleetContext())
            {
                var reading = await db.VehicleOdometerHistories.SingleAsync(row => row.Id == current.Id);
                reading.SoftDelete("Test");
                await db.SaveChangesAsync();
            }

            var stale = await ReadJsonAsync(await client.GetAsync(vehiclePath + "/status"));
            Assert.Equal("Stale", stale.GetProperty("status").GetString());
            Assert.All(stale.GetProperty("services").EnumerateArray(),
                row => Assert.Equal("Stale", row.GetProperty("status").GetString()));
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task TripComparisonUsesCompletedBookingCohortAndCopilotKeepsVerifiedNumbers()
    {
        await using var testHost = new FleetApiTestHost(chat: new UnavailableCopilot());
        try
        {
            using var client = await SignInAdminAsync(testHost);
            var fleet = CreateFleet(new DateOnly(2026, 11, 1));
            // 1 November in Kolkata begins at 18:30 UTC on 31 October.
            var date = new DateTime(2026, 10, 31, 18, 30, 0, DateTimeKind.Utc);
            var included = PlanTrip(fleet, date);
            included.CompleteTrip(null, date.AddDays(1), 100, null, 2, 0);
            var excluded = new Trip("TRIP-OUTSIDE", fleet.Customer.Id, fleet.Vehicle.Id, fleet.Driver.Id, null,
                "Origin", "Destination", date.AddSeconds(-1), 400, null, null, TripTypeEnum.OneWay);
            excluded.CompleteTrip(null, date.AddDays(1), 100, null, 2, 0);
            var withoutDistance = new Trip("TRIP-NO-DISTANCE", fleet.Customer.Id, fleet.Vehicle.Id, fleet.Driver.Id, null,
                "Origin", "Destination", date, 50, null, null, TripTypeEnum.OneWay);
            withoutDistance.CompleteTrip(null, date.AddDays(1), 0, null, 2, 0);
            await using (var db = testHost.CreateFleetContext())
            {
                AddFleet(db, fleet);
                db.AddRange(included, excluded, withoutDistance,
                    new TripExpense(included.Id, TripExpenseTypeEnum.Toll, date, 25, null, null),
                    new FuelEntry(included.Id, fleet.Vehicle.Id, fleet.Driver.Id, null, date, null, null,
                        5, 100, PaymentModeEnum.Cash, null, null),
                    new FuelEntry(withoutDistance.Id, fleet.Vehicle.Id, fleet.Driver.Id, null, date, null, null,
                        5, 100, PaymentModeEnum.Cash, null, null));
                await db.SaveChangesAsync();
            }

            var report = await ReadJsonAsync(await client.GetAsync(
                "/api/analytics/vehicle-trip-comparison?from=2026-11-01&until=2026-12-01"));
            var row = Assert.Single(report.GetProperty("vehicles").EnumerateArray());
            Assert.Equal(2, row.GetProperty("tripCount").GetInt32());
            Assert.Equal(125, row.GetProperty("profit").GetDecimal());
            Assert.Equal(5, row.GetProperty("fuelCostPerKm").GetDecimal());

            var answer = await PostAsync(client, "/api/ai/conversation",
                new { question = "Compare profit and fuel cost from 2026-11-01 to 2026-11-30." });
            Assert.Equal("provider unavailable", answer.GetProperty("explanationStatus").GetString());
            var copilot = Assert.Single(answer.GetProperty("tripComparison").GetProperty("vehicles").EnumerateArray());
            Assert.Equal(row.GetProperty("profit").GetDecimal(), copilot.GetProperty("profit").GetDecimal());
            Assert.Equal(row.GetProperty("fuelCostPerKm").GetDecimal(), copilot.GetProperty("fuelCostPerKm").GetDecimal());

            var followUp = await PostAsync(client, "/api/ai/conversation", new
            {
                question = "What about the first one?",
                contextToken = answer.GetProperty("contextToken").GetString()
            });
            Assert.Equal(fleet.Vehicle.Id, Assert.Single(followUp.GetProperty("tripComparison").GetProperty("vehicles")
                .EnumerateArray()).GetProperty("vehicleId").GetGuid());
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task ReceivablesAndCashSnapshotUseAllocatedBalancesAndShowEarlyFundingGap()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = await SignInAdminAsync(testHost);
            var now = DateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var nextMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(1);
            var fleet = CreateFleet(today);
            var trip = PlanTrip(fleet, now);
            trip.CompleteTrip(null, now, 50, null, 2, 0);
            var invoice = new Invoice(trip.Id, fleet.Customer.Id, "INV-CASH-TEST", today, today.AddDays(-1), 50000, 0, null);
            var payment = new Payment(fleet.Customer.Id, "PAY-CASH-TEST", today, 20000, PaymentModeEnum.Cash, null, null);
            var loan = new VehicleLoan(fleet.Vehicle.Id, "Test lender", 500000, 8, 36, 35000,
                today, today.AddYears(3));
            var installment = new EMIInstallment(loan.Id, 1, nextMonth, 35000, "Test");
            installment.MarkAsPaid(today, 5000, 0, "Partial payment");

            await using (var db = testHost.CreateFleetContext())
            {
                AddFleet(db, fleet);
                db.AddRange(trip, invoice, payment, loan, installment);
                await db.SaveChangesAsync();
            }

            var initial = await ReadJsonAsync(await client.GetAsync("/api/receivables/summary"));
            Assert.Equal(0, initial.GetProperty("outstanding").GetDecimal());
            await PostAsync(client, $"/api/invoices/{invoice.Id}/issue", new { });
            await PostAsync(client, "/api/paymentallocations", new { paymentId = payment.Id, invoiceId = invoice.Id, allocatedAmount = 20000 });
            var summary = await ReadJsonAsync(await client.GetAsync("/api/receivables/summary"));
            Assert.Equal(30000, summary.GetProperty("outstanding").GetDecimal());
            Assert.Equal(30000, summary.GetProperty("overdue").GetDecimal());
            Assert.Equal(1, summary.GetProperty("customerCount").GetInt32());

            var list = await ReadJsonAsync(await client.GetAsync("/api/receivables/customers?overdueOnly=true"));
            Assert.Equal(30000, Assert.Single(list.GetProperty("items").EnumerateArray()).GetProperty("outstanding").GetDecimal());
            var details = await ReadJsonAsync(await client.GetAsync($"/api/receivables/customers/{fleet.Customer.Id}/invoices"));
            Assert.Equal(invoice.Id, Assert.Single(details.GetProperty("items").EnumerateArray()).GetProperty("invoiceId").GetGuid());

            var snapshotId = Guid.NewGuid();
            var input = new
            {
                snapshotId, openingBalance = 10000,
                receipts = new[] { new { sourceId = invoice.Id, date = nextMonth.AddDays(2) } }
            };
            var response = await PostAsync(client, "/api/fleet-cash-forecast/snapshots", input);
            var forecast = response.GetProperty("data");
            Assert.Equal(30000, forecast.GetProperty("financingDue").GetDecimal());
            Assert.Equal(30000, forecast.GetProperty("datedReceipts").GetDecimal());
            Assert.Equal(20000, forecast.GetProperty("peakShortfall").GetDecimal());
            Assert.Equal(nextMonth.ToString("yyyy-MM-dd"), forecast.GetProperty("minimumBalanceDate").GetString());
            var retry = await PostAsync(client, "/api/fleet-cash-forecast/snapshots", input);
            Assert.Equal(forecast.GetProperty("asOf").GetDateTime(), retry.GetProperty("data").GetProperty("asOf").GetDateTime());
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task AgreedRateStaysOnBookingAndInvoiceDeductionRequiresIndependentPosting()
    {
        await using var testHost = new FleetApiTestHost(chat: new UnavailableCopilot());
        try
        {
            using var requester = await SignInAdminAsync(testHost);
            using var approver = testHost.CreateHttpsClient();
            const string email = "billing-approver@example.test";
            const string password = "Fleet-Approval!2026";
            await using (var scope = testHost.Services.CreateAsyncScope())
                Assert.True((await scope.ServiceProvider.GetRequiredService<StaffAccounts>()
                    .BootstrapSuperAdminAsync(email, password, CancellationToken.None)).Succeeded);
            await LoginAsync(approver, email, password);

            var now = DateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var fleet = CreateFleet(today);
            await using (var db = testHost.CreateFleetContext())
            {
                AddFleet(db, fleet);
                await db.SaveChangesAsync();
            }

            const string agreements = "/api/trip-pricing/agreements";
            var terms = new
            {
                customerId = fleet.Customer.Id, vehicleTypeId = 2, effectiveFrom = today.AddDays(-2),
                rate = 100000, sourceReference = "Confirmed trip rate"
            };
            var rate = (await PostAsync(requester, agreements, terms)).GetProperty("data").GetGuid();
            using var overlap = await SendAsync(requester, HttpMethod.Post, agreements, terms);
            Assert.Equal(HttpStatusCode.BadRequest, overlap.StatusCode);
            var listed = await ReadJsonAsync(await requester.GetAsync(agreements));
            Assert.Equal(rate, Assert.Single(listed.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
            var quote = await ReadJsonAsync(await requester.GetAsync(
                $"/api/trip-pricing/quote?customerId={fleet.Customer.Id}&vehicleId={fleet.Vehicle.Id}&bookingDate={Uri.EscapeDataString(now.ToString("O"))}"));
            Assert.Equal(rate, quote.GetProperty("agreementId").GetGuid());

            var response = await PostAsync(requester, "/api/trips", new
            {
                customerId = fleet.Customer.Id, vehicleId = fleet.Vehicle.Id, driverId = fleet.Driver.Id,
                sourceLocation = "Origin", destinationLocation = "Destination", bookingDate = now,
                freightAmount = 100000, tripType = 1
            });
            var tripId = response.GetProperty("data").GetProperty("id").GetGuid();
            await PostAsync(requester, $"{agreements}/{rate}/deactivate", new { });
            await PostAsync(requester, agreements, new
            {
                customerId = fleet.Customer.Id, vehicleTypeId = 2, effectiveFrom = today.AddDays(-1),
                rate = 110000, sourceReference = "Revised trip rate"
            });
            var booked = await ReadJsonAsync(await requester.GetAsync($"/api/trip-pricing/bookings/{tripId}"));
            Assert.Equal(rate, booked.GetProperty("agreementId").GetGuid());
            Assert.Equal(100000, booked.GetProperty("bookedFreight").GetDecimal());

            var invoice = new Invoice(tripId, fleet.Customer.Id, "INV-APPROVAL", today, today.AddDays(30), 100000, 0, null);
            var payment = new Payment(fleet.Customer.Id, "PAY-APPROVAL", today, 95000, PaymentModeEnum.Cash, null, null);
            await using (var db = testHost.CreateFleetContext())
            {
                var trip = await db.Trips.SingleAsync(row => row.Id == tripId);
                trip.CompleteTrip(null, now.AddHours(1), 50, null, 1, 0);
                invoice.Issue("Test");
                db.AddRange(invoice, payment);
                await db.SaveChangesAsync();
            }

            const string adjustments = "/api/invoice-adjustments";
            var id = Guid.NewGuid();
            object Deduction(Guid adjustmentId) => new
            {
                id = adjustmentId, invoiceId = invoice.Id, kind = "Deduction", amount = 10000,
                reason = "Claim reviewed", evidenceReference = "Claim 42"
            };
            var reconciliationPath = $"{adjustments}/trips/{tripId}";
            async Task<Guid> Revision(HttpClient client, Guid adjustmentId) =>
                (await ReadJsonAsync(await client.GetAsync(adjustments))).GetProperty("items").EnumerateArray()
                    .Single(row => row.GetProperty("id").GetGuid() == adjustmentId).GetProperty("revision").GetGuid();

            await PostAsync(requester, adjustments, Deduction(id));
            var pending = await ReadJsonAsync(await requester.GetAsync(reconciliationPath));
            Assert.Equal(10000, pending.GetProperty("pendingDeductions").GetDecimal());
            Assert.Equal(100000, pending.GetProperty("billedAmount").GetDecimal());
            var revision = await Revision(requester, id);
            using var selfApproval = await SendAsync(requester, HttpMethod.Post, $"{adjustments}/{id}/review",
                new { revision, approve = true });
            Assert.Equal(HttpStatusCode.BadRequest, selfApproval.StatusCode);
            await PostAsync(approver, $"{adjustments}/{id}/review", new { revision, approve = true });
            await PostAsync(requester, "/api/paymentallocations", new { paymentId = payment.Id, invoiceId = invoice.Id, allocatedAmount = 95000 });
            using var stale = await SendAsync(approver, HttpMethod.Post, $"{adjustments}/{id}/post",
                new { revision = await Revision(approver, id), effectiveDate = today });
            Assert.Equal(HttpStatusCode.BadRequest, stale.StatusCode);

            var updatedId = Guid.NewGuid();
            await PostAsync(requester, adjustments, Deduction(updatedId));
            await PostAsync(approver, $"{adjustments}/{updatedId}/review",
                new { revision = await Revision(approver, updatedId), approve = true });
            var posting = new { revision = await Revision(approver, updatedId), effectiveDate = today };
            await PostAsync(approver, $"{adjustments}/{updatedId}/post", posting);
            await PostAsync(approver, $"{adjustments}/{updatedId}/post", posting);

            var posted = await ReadJsonAsync(await requester.GetAsync(reconciliationPath));
            Assert.Equal(90000, posted.GetProperty("billedAmount").GetDecimal());
            Assert.Equal(10000, posted.GetProperty("postedDeductions").GetDecimal());
            Assert.Equal(5000, posted.GetProperty("creditBalance").GetDecimal());
            var balances = await ReadJsonAsync(await requester.GetAsync("/api/receivables/summary"));
            Assert.Equal(0, balances.GetProperty("outstanding").GetDecimal());

            var copilot = await PostAsync(requester, "/api/ai/conversation",
                new { question = "Why was INV-APPROVAL billed differently from the booked amount?" });
            Assert.Equal("provider unavailable", copilot.GetProperty("explanationStatus").GetString());
            Assert.Equal(posted.GetProperty("billedAmount").GetDecimal(),
                copilot.GetProperty("billingReconciliation").GetProperty("billedAmount").GetDecimal());

            var queue = await PostAsync(requester, "/api/ai/conversation",
                new { question = "Show posted invoice adjustments." });
            Assert.Equal(updatedId, Assert.Single(queue.GetProperty("adjustmentStatus").GetProperty("requests")
                .EnumerateArray()).GetProperty("id").GetGuid());
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    private sealed class UnavailableCopilot : IChatService
    {
        public Task<string> AskAsync(string prompt, CancellationToken cancellationToken = default,
            IReadOnlyList<string>? recentQuestions = null, string? maintenanceContext = null) =>
            throw new TimeoutException();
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

    private static async Task AddLegacyFleetAsync(FleetDbContext db, FleetRecords fleet)
    {
        db.AddRange(fleet.Customer, fleet.Driver);
        await db.SaveChangesAsync();
        foreach (var vehicle in new[] { fleet.Vehicle, fleet.OtherVehicle })
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [Vehicles] ([Id], [VehicleNumber], [Manufacturer], [Model], [ManufacturingYear],
                    [VehicleType], [OwnershipType], [FuelType], [VehicleStatus], [PurchasePrice], [CurrentOdometer],
                    [IsActive], [IsDeleted], [CreatedAt])
                VALUES ({vehicle.Id}, {vehicle.VehicleNumber}, {vehicle.Manufacturer}, {vehicle.Model},
                    {vehicle.ManufacturingYear}, {vehicle.VehicleType.ToString()}, {vehicle.OwnershipType.ToString()},
                    {vehicle.FuelType.ToString()}, {vehicle.VehicleStatus.ToString()}, {vehicle.PurchasePrice},
                    {vehicle.CurrentOdometer}, {vehicle.IsActive}, {vehicle.IsDeleted}, {vehicle.CreatedAt});
                """);
    }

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
