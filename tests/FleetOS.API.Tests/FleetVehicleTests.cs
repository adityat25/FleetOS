using System.Net;
using System.Text.Json;
using FleetOS.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static FleetOS.API.Tests.AuthenticationTests;

namespace FleetOS.API.Tests;

public sealed class FleetVehicleTests
{
    [Fact]
    public async Task LegacyDataSurvivesUpgradeAndTripAttachmentsFollowDispatch()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            var trailerId = Guid.NewGuid();
            var docId = Guid.NewGuid();
            await using (var db = testHost.CreateFleetContext())
            {
                await db.GetService<IMigrator>().MigrateAsync("20261130184958_SyncAnalyticsSchema");
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO [Trucks] ([Id], [OwnershipType], [TruckNumber], [RegistrationNumber], [ChassisNumber],
                        [EngineNumber], [Model], [Manufacturer], [ManufacturingYear], [FuelType], [TruckCategory],
                        [CapacityTon], [PurchasePrice], [CurrentOdometer], [TruckStatus], [IsActive], [IsDeleted], [CreatedAt])
                    VALUES ({trailerId}, N'Owned', N'TRL-LEGACY', N'TRL-REG', N'TRL-CHASSIS', N'TRL-ENGINE',
                        N'Trailer Model', N'Legacy Maker', 2020, N'Diesel', N'Trailer', 8, 2500, 91, N'Available', 1, 0, SYSUTCDATETIME());
                    INSERT INTO [TruckDocuments] ([Id], [TruckId], [DocumentType], [DocumentNumber], [IssueDate],
                        [ExpiryDate], [IsCurrent], [IsActive], [IsDeleted], [CreatedAt])
                    VALUES ({docId}, {trailerId}, N'Insurance', N'LEGACY-DOC', '2025-01-01', '2027-01-01', 1, 1, 0, SYSUTCDATETIME());
                    """);
            }

            using var client = testHost.CreateHttpsClient();
            const string email = "fleetadmin@example.test";
            var password = $"Fleet!{Guid.NewGuid():N}7a";
            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var bootstrap = await scope.ServiceProvider.GetRequiredService<StaffAccounts>()
                    .BootstrapAdminAsync(email, password, CancellationToken.None);
                Assert.True(bootstrap.Succeeded);
            }
            await LoginAsync(client, email, password);

            var migrated = await GetDataAsync(client, $"/api/vehicles/{trailerId}");
            Assert.Equal(trailerId, migrated.GetProperty("id").GetGuid());
            Assert.Equal(6, migrated.GetProperty("vehicleType").GetInt32());
            Assert.Equal("TRL-LEGACY", migrated.GetProperty("vehicleNumber").GetString());
            Assert.False(migrated.TryGetProperty("truckNumber", out _));
            var document = await GetDataAsync(client, $"/api/vehicledocuments/{docId}");
            Assert.Equal(trailerId, document.GetProperty("vehicleId").GetGuid());
            Assert.Equal("LEGACY-DOC", document.GetProperty("documentNumber").GetString());
            Assert.False(document.TryGetProperty("truckId", out _));

            foreach (var route in new[]
            {
                "/api/trucks", "/api/truckdocuments", "/api/truckodometers", "/api/truckbreakdowns",
                "/api/truckloans", "/api/dashboard/truck-status", "/api/billing-lookups/trucks"
            })
            {
                using var retired = await client.GetAsync(route);
                Assert.Equal(HttpStatusCode.NotFound, retired.StatusCode);
            }

            var vanId = await CreateVehicleAsync(client, "VAN-NEW", 2, 5);
            var carId = await CreateVehicleAsync(client, "CAR-NEW", 4, 2);
            var containerId = await CreateVehicleAsync(client, "CON-NEW", 7, null);
            var commercialVehicleId = (await PostDataAsync(client, "/api/vehicles", new
            {
                vehicleNumber = "COMMERCIAL-NEW", vehicleType = 1, vehicleCategory = 3, ownershipType = 1,
                registrationNumber = "COMMERCIAL-REG", chassisNumber = "COMMERCIAL-CHASSIS", engineNumber = "COMMERCIAL-ENGINE",
                manufacturer = "Fleet Maker", model = "Fleet Model", manufacturingYear = 2024, fuelType = 1, capacityTon = 10
            })).GetGuid();
            Assert.Equal(1, (await GetDataAsync(client, $"/api/vehicles/{commercialVehicleId}")).GetProperty("vehicleType").GetInt32());
            var cars = await GetDataAsync(client, "/api/vehicles?vehicleType=Car&search=CAR");
            Assert.Equal(carId, Assert.Single(cars.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
            var attachments = await GetDataAsync(client, "/api/vehicles?towable=true");
            Assert.Equal(2, attachments.GetProperty("totalRecords").GetInt32());
            var fleet = await GetDataAsync(client, "/api/vehicles");
            Assert.Equal(5, fleet.GetProperty("totalRecords").GetInt32());
            var genericLookup = await ReadJsonAsync(await client.GetAsync("/api/billing-lookups/vehicles?search=VAN"));
            Assert.Equal(vanId, Assert.Single(genericLookup.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());

            var customerId = (await PostDataAsync(client, "/api/customers", new
            {
                customerCode = "C-MIX", customerName = "Mixed fleet customer", customerType = 2
            })).GetGuid();
            var driverId = await CreateDriverAsync(client, "D-VAN");
            var secondDriverId = await CreateDriverAsync(client, "D-CAR");

            using var invalid = await SendAsync(client, HttpMethod.Post, "/api/trips", new
            {
                customerId, vehicleId = vanId, driverId, sourceLocation = "Origin", destinationLocation = "Destination",
                bookingDate = DateTime.UtcNow, freightAmount = 400, tripType = 1, attachedVehicleIds = new[] { carId }
            });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

            var trip = await PostDataAsync(client, "/api/trips", new
            {
                customerId, vehicleId = vanId, driverId, sourceLocation = "Origin", destinationLocation = "Destination",
                bookingDate = DateTime.UtcNow, freightAmount = 400, tripType = 1, attachedVehicleIds = new[] { trailerId, containerId }
            });
            var tripId = trip.GetProperty("id").GetGuid();
            Assert.Equal(vanId, trip.GetProperty("vehicleId").GetGuid());
            Assert.False(trip.TryGetProperty("truckId", out _));

            // Omitting the attachment field preserves the existing selection.
            using var edit = await SendAsync(client, HttpMethod.Put, $"/api/trips/{tripId}", new
            {
                customerId, vehicleId = vanId, driverId, sourceLocation = "Origin", destinationLocation = "Updated",
                freightAmount = 400, tripType = 1
            });
            Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
            var details = await GetDataAsync(client, $"/api/trips/{tripId}");
            Assert.Equal(new[] { trailerId, containerId }.Order(), details.GetProperty("vehicleAttachments")
                .EnumerateArray().Select(row => row.GetProperty("vehicleId").GetGuid()).Order());
            Assert.Equal(JsonValueKind.Null, details.GetProperty("loadWeight").ValueKind);

            var competingTripId = (await PostDataAsync(client, "/api/trips", new
            {
                customerId, vehicleId = carId, driverId = secondDriverId, sourceLocation = "Origin", destinationLocation = "Destination",
                bookingDate = DateTime.UtcNow, freightAmount = 200, tripType = 1, attachedVehicleIds = new[] { trailerId }
            })).GetProperty("id").GetGuid();

            var now = DateTime.UtcNow;
            await PostSuccessAsync(client, $"/api/trips/{tripId}/start", new { actualStartDate = now });
            using var deleteActive = await SendAsync(client, HttpMethod.Delete, $"/api/vehicles/{trailerId}", null);
            Assert.Equal(HttpStatusCode.BadRequest, deleteActive.StatusCode);
            using var conflicting = await SendAsync(client, HttpMethod.Post, $"/api/trips/{competingTripId}/start", new { actualStartDate = now });
            Assert.Equal(HttpStatusCode.BadRequest, conflicting.StatusCode);
            await PostSuccessAsync(client, $"/api/trips/{competingTripId}/cancel", new { remarks = "Trip withdrawn" });
            foreach (var vehicleId in new[] { vanId, trailerId, containerId })
                Assert.Equal(2, (await GetDataAsync(client, $"/api/vehicles/{vehicleId}")).GetProperty("status").GetInt32());

            await PostSuccessAsync(client, $"/api/trips/{tripId}/complete", new
            {
                actualEndDate = now.AddHours(1), actualDistanceKm = 32, actualTravelHours = 1, actualTollAmount = 0
            });
            foreach (var vehicleId in new[] { vanId, trailerId, containerId })
                Assert.Equal(1, (await GetDataAsync(client, $"/api/vehicles/{vehicleId}")).GetProperty("status").GetInt32());
            var completed = await GetDataAsync(client, $"/api/trips/{tripId}");
            Assert.Equal(JsonValueKind.Null, completed.GetProperty("actualFuelLiters").ValueKind);
            Assert.Equal(2, completed.GetProperty("vehicleAttachments").GetArrayLength());

            var invoiceId = (await PostDataAsync(client, "/api/invoices", new
            {
                tripId, customerId, invoiceDate = "2026-12-01", dueDate = "2026-12-31", freightAmount = 400, gstAmount = 0
            })).GetGuid();
            Assert.Equal(400, (await GetDataAsync(client, $"/api/invoices/{invoiceId}")).GetProperty("totalAmount").GetDecimal());
            Assert.Empty((await GetDataAsync(client, "/api/analytics/fuel-consumption")).EnumerateArray());

            await using var upgradedDb = testHost.CreateFleetContext();
            var migrator = upgradedDb.GetService<IMigrator>();
            await migrator.MigrateAsync("20261201034356_GeneralizeFleetVehicles");
            var previousVehicleId = await upgradedDb.Database.SqlQuery<Guid>($"""
                SELECT [TruckId] AS [Value] FROM [TruckDocuments] WHERE [Id] = {docId}
                """).SingleAsync();
            Assert.Equal(trailerId, previousVehicleId);

            await migrator.MigrateAsync();
            var retainedDocument = await upgradedDb.VehicleDocuments.SingleAsync(row => row.Id == docId);
            Assert.Equal(trailerId, retainedDocument.VehicleId);
            var retiredIdentifiers = await upgradedDb.Database.SqlQueryRaw<int>("""
                SELECT COUNT(*) AS [Value]
                FROM (
                    SELECT [name] FROM sys.objects WHERE [is_ms_shipped] = 0
                    UNION ALL
                    SELECT [name] FROM sys.columns WHERE OBJECTPROPERTY([object_id], 'IsUserTable') = 1
                    UNION ALL
                    SELECT [name] FROM sys.indexes WHERE OBJECTPROPERTY([object_id], 'IsUserTable') = 1
                ) AS identifiers
                WHERE LOWER([name]) LIKE N'%truck%'
                """).SingleAsync();
            Assert.Equal(0, retiredIdentifiers);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    private static async Task<Guid> CreateVehicleAsync(HttpClient client, string vehicleNumber, int vehicleType, int? fuelType) =>
        (await PostDataAsync(client, "/api/vehicles", new
        {
            vehicleNumber, vehicleType, fuelType, ownershipType = 1, manufacturer = "Fleet Maker", model = "Fleet Model", manufacturingYear = 2024
        })).GetGuid();

    private static async Task<Guid> CreateDriverAsync(HttpClient client, string driverCode) =>
        (await PostDataAsync(client, "/api/drivers", new
        {
            driverCode, driverName = driverCode, phoneNumber = "5550101", joiningDate = "2025-01-01", salary = 0
        })).GetGuid();

    private static async Task PostSuccessAsync(HttpClient client, string path, object body)
    {
        using var response = await SendAsync(client, HttpMethod.Post, path, body);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    private static async Task<JsonElement> PostDataAsync(HttpClient client, string path, object body)
    {
        using var response = await SendAsync(client, HttpMethod.Post, path, body);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await ReadJsonAsync(response)).GetProperty("data");
    }

    private static async Task<JsonElement> GetDataAsync(HttpClient client, string path) =>
        (await ReadJsonAsync(await client.GetAsync(path))).GetProperty("data");
}
