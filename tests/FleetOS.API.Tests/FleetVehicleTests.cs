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

    [Fact]
    public async Task VehicleCrewKeepsDriverAndSupportAssignmentsWithTheirHistory()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = testHost.CreateHttpsClient();
            const string email = "crewadmin@example.test";
            var password = $"Fleet!{Guid.NewGuid():N}7a";
            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var bootstrap = await scope.ServiceProvider.GetRequiredService<StaffAccounts>()
                    .BootstrapAdminAsync(email, password, CancellationToken.None);
                Assert.True(bootstrap.Succeeded);
            }
            await LoginAsync(client, email, password);

            var busId = await CreateVehicleAsync(client, "BUS-CREW", 5, 1);
            var truckId = (await PostDataAsync(client, "/api/vehicles", new
            {
                vehicleNumber = "CREW-TRUCK", vehicleType = 1, ownershipType = 1, registrationNumber = "CREW-REG",
                manufacturer = "Fleet Maker", model = "Fleet Model", manufacturingYear = 2024, fuelType = 1, capacityTon = 10
            })).GetGuid();
            var driverId = await CreateDriverAsync(client, "D-CREW");
            var driverAssignmentId = (await PostDataAsync(client, "/api/driverassignments",
                new { driverId, vehicleId = busId, assignedDate = DateTime.UtcNow })).GetGuid();

            var rosterPath = $"/api/vehicles/{busId}/crew";
            var initialRoster = await ReadJsonAsync(await client.GetAsync(rosterPath));
            var today = initialRoster.GetProperty("today").GetString()!;
            var assignedOn = DateOnly.ParseExact(today, "yyyy-MM-dd").AddDays(-2);
            var conductorAssignmentId = (await PostDataAsync(client, rosterPath,
                new { newMemberName = "Bus Conductor", role = 2, assignedOn })).GetGuid();
            var cleanerAssignmentId = (await PostDataAsync(client, rosterPath,
                new { newMemberName = "Bus Cleaner", role = 3, assignedOn })).GetGuid();

            var roster = await ReadJsonAsync(await client.GetAsync(rosterPath));
            var crew = roster.GetProperty("assignments").EnumerateArray().ToArray();
            Assert.Equal(3, crew.Length);
            Assert.Contains(crew, row => row.GetProperty("id").GetGuid() == driverAssignmentId && row.GetProperty("role").GetInt32() == 1);
            Assert.Contains(crew, row => row.GetProperty("id").GetGuid() == conductorAssignmentId && row.GetProperty("role").GetInt32() == 2);
            Assert.Contains(crew, row => row.GetProperty("id").GetGuid() == cleanerAssignmentId && row.GetProperty("role").GetInt32() == 3);

            var releasePath = $"{rosterPath}/{cleanerAssignmentId}/release";
            using (var invalid = await SendAsync(client, HttpMethod.Put, releasePath, new { releasedOn = assignedOn.AddDays(-1) }))
                Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            using (var release = await SendAsync(client, HttpMethod.Put, releasePath, new { releasedOn = today }))
                Assert.Equal(HttpStatusCode.OK, release.StatusCode);

            var truckPath = $"/api/vehicles/{truckId}/crew";
            var truckRoster = await ReadJsonAsync(await client.GetAsync(truckPath));
            var available = Assert.Single(truckRoster.GetProperty("availableMembers").EnumerateArray());
            var crewMemberId = available.GetProperty("id").GetGuid();
            Assert.Equal("Bus Cleaner", available.GetProperty("name").GetString());
            using (var overlap = await SendAsync(client, HttpMethod.Post, truckPath, new { crewMemberId, role = 3, assignedOn }))
                Assert.Equal(HttpStatusCode.BadRequest, overlap.StatusCode);

            await PostDataAsync(client, truckPath, new { crewMemberId, role = 3, assignedOn = today });
            using (var duplicate = await SendAsync(client, HttpMethod.Post, rosterPath, new { crewMemberId, role = 3, assignedOn = today }))
                Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

            roster = await ReadJsonAsync(await client.GetAsync(rosterPath));
            var history = roster.GetProperty("assignments").EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == cleanerAssignmentId);
            Assert.Equal(today, history.GetProperty("releasedOn").GetString());
            truckRoster = await ReadJsonAsync(await client.GetAsync(truckPath));
            var truckCleaner = Assert.Single(truckRoster.GetProperty("assignments").EnumerateArray());
            Assert.Equal("Bus Cleaner", truckCleaner.GetProperty("name").GetString());
            Assert.Equal(JsonValueKind.Null, truckCleaner.GetProperty("releasedOn").ValueKind);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task CrewPayUsesDutyAndAssignmentDatesForVehicleTotalsAndChargesTheActualTripCrew()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = testHost.CreateHttpsClient();
            const string email = "crewpay@example.test";
            var password = $"Fleet!{Guid.NewGuid():N}7a";
            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var result = await scope.ServiceProvider.GetRequiredService<StaffAccounts>()
                    .BootstrapAdminAsync(email, password, CancellationToken.None);
                Assert.True(result.Succeeded);
            }
            await LoginAsync(client, email, password);

            var utcToday = DateTime.UtcNow;
            var month = new DateOnly(utcToday.Year, utcToday.Month, 1).AddMonths(-1);
            var until = month.AddMonths(1);
            var changeVehicleOn = month.AddDays(10);
            var busId = await CreateVehicleAsync(client, "BUS-PAY", 5, 1);
            var vanId = await CreateVehicleAsync(client, "VAN-PAY", 2, 1);
            var busCrew = $"/api/vehicles/{busId}/crew";
            var vanCrew = $"/api/vehicles/{vanId}/crew";
            var daily = await AddCrewMemberAsync("Daily Cleaner", 3, 1, 500);
            var perTrip = await AddCrewMemberAsync("Trip Conductor", 2, 2, 350);
            var monthlyPay = (until.DayNumber - month.DayNumber) * 100m;
            var monthly = await AddCrewMemberAsync("Monthly Cleaner", 3, 3, monthlyPay);

            var directory = await GetDataAsync(client, "/api/crew-members?search=Trip");
            var profile = Assert.Single(directory.GetProperty("items").EnumerateArray());
            Assert.Equal(perTrip, profile.GetProperty("id").GetGuid());
            Assert.Equal(2, profile.GetProperty("defaultRole").GetInt32());
            Assert.Equal(350m, profile.GetProperty("currentRate").GetProperty("amount").GetDecimal());

            var dailyAssignment = (await PostDataAsync(client, busCrew, new { crewMemberId = daily, role = 3, assignedOn = month })).GetGuid();
            var monthlyAssignment = (await PostDataAsync(client, busCrew, new { crewMemberId = monthly, role = 3, assignedOn = month })).GetGuid();
            using (var release = await SendAsync(client, HttpMethod.Put, $"{busCrew}/{monthlyAssignment}/release",
                new { releasedOn = changeVehicleOn }))
                Assert.Equal(HttpStatusCode.OK, release.StatusCode);
            await PostDataAsync(client, vanCrew, new { crewMemberId = monthly, role = 3, assignedOn = changeVehicleOn });

            var dutyOn = month.AddDays(1);
            await PostSuccessAsync(client, $"{busCrew}/{dailyAssignment}/duty", new { dutyOn });
            using (var duplicate = await SendAsync(client, HttpMethod.Post, $"{busCrew}/{dailyAssignment}/duty", new { dutyOn }))
                Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

            var driverId = await CreateDriverAsync(client, "D-PAY");
            var customerId = (await PostDataAsync(client, "/api/customers", new
            {
                customerCode = "C-PAY", customerName = "Crew pay customer", customerType = 2
            })).GetGuid();
            var start = month.AddDays(3).ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);
            var tripId = (await PostDataAsync(client, "/api/trips", new
            {
                customerId, vehicleId = busId, driverId, sourceLocation = "Origin", destinationLocation = "Destination",
                bookingDate = start, freightAmount = 2000, tripType = 1
            })).GetProperty("id").GetGuid();
            await PostSuccessAsync(client, $"/api/trips/{tripId}/start", new { actualStartDate = start, crewMemberIds = new[] { perTrip } });
            await PostSuccessAsync(client, $"/api/trips/{tripId}/complete", new
            {
                actualEndDate = start.AddHours(1), actualDistanceKm = 35, actualTravelHours = 1, actualTollAmount = 0
            });
            var trip = await GetDataAsync(client, $"/api/trips/{tripId}");
            Assert.Equal("Trip Conductor", Assert.Single(trip.GetProperty("crew").EnumerateArray()).GetProperty("name").GetString());
            Assert.Equal(350m, trip.GetProperty("totalExpense").GetDecimal());
            Assert.Equal(1650m, trip.GetProperty("netProfit").GetDecimal());

            var comparison = await ReadJsonAsync(await client.GetAsync(
                $"/api/analytics/vehicle-trip-comparison?from={month:yyyy-MM-dd}&until={until:yyyy-MM-dd}"));
            var rows = comparison.GetProperty("vehicles").EnumerateArray().ToDictionary(x => x.GetProperty("vehicleId").GetGuid());
            Assert.Equal(500m, rows[busId].GetProperty("dailyCrewPay").GetDecimal());
            Assert.Equal(1000m, rows[busId].GetProperty("monthlyCrewPay").GetDecimal());
            Assert.Equal(150m, rows[busId].GetProperty("profit").GetDecimal());
            Assert.Equal(0, rows[vanId].GetProperty("tripCount").GetInt32());
            Assert.Equal(-(monthlyPay - 1000m), rows[vanId].GetProperty("profit").GetDecimal());

            var monthlyProfit = await GetDataAsync(client, "/api/dashboard/monthly-profit");
            var fleetMonth = monthlyProfit.EnumerateArray().Single(x =>
                x.GetProperty("year").GetInt32() == month.Year && x.GetProperty("month").GetInt32() == month.Month);
            Assert.Equal(350m + 500m + monthlyPay, fleetMonth.GetProperty("expense").GetDecimal());

            async Task<Guid> AddCrewMemberAsync(string name, int defaultRole, int payBasis, decimal amount) =>
                (await PostDataAsync(client, "/api/crew-members", new
                {
                    name, defaultRole, rate = new { payBasis, amount, effectiveFrom = month }
                })).GetGuid();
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
