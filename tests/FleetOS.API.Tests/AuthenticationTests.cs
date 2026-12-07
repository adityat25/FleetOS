using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FleetOS.AI.Interfaces;
using FleetOS.Application.Authentication;
using FleetOS.Infrastructure.Authentication;
using FleetOS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace FleetOS.API.Tests;

public sealed class AuthenticationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DevelopmentSeedCreatesOrUpgradesTheSameSuperAdminAccount(bool upgradeExisting)
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var client = testHost.CreateHttpsClient();
            const string password = "password";
            string? legacyHash = null;
            string? legacyToken = null;
            if (upgradeExisting)
            {
                await using (var scope = testHost.Services.CreateAsyncScope())
                {
                    var users = scope.ServiceProvider.GetRequiredService<UserManager<StaffUser>>();
                    var legacy = new StaffUser
                    {
                        Id = StaffAccounts.DevelopmentAccountId,
                        UserName = "admin",
                        Email = "admin@fleetos.local",
                        EmailConfirmed = true
                    };
                    legacy.PasswordHash = legacyHash = users.PasswordHasher.HashPassword(legacy, password);
                    Assert.True((await users.CreateAsync(legacy)).Succeeded);
                    Assert.True((await users.AddToRoleAsync(legacy, FleetRoles.Admin)).Succeeded);
                }

                using var oldLogin = await SendAsync(client, HttpMethod.Post, "/api/auth/login", new { username = "admin", password });
                var previousSession = await ReadJsonAsync(oldLogin);
                legacyToken = previousSession.GetProperty("accessToken").GetString();
            }

            string? originalHash;
            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var accounts = scope.ServiceProvider.GetRequiredService<StaffAccounts>();
                var result = await accounts.SeedDevelopmentAccountAsync(CancellationToken.None);
                Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));

                var db = scope.ServiceProvider.GetRequiredService<FleetIdentityDbContext>();
                var user = await db.Users.SingleAsync();
                Assert.Equal(StaffAccounts.DevelopmentAccountId, user.Id);
                Assert.Equal("test", user.UserName);
                originalHash = user.PasswordHash;
                Assert.NotNull(originalHash);
                Assert.NotEqual(password, originalHash);
                if (legacyHash is not null)
                    Assert.Equal(legacyHash, originalHash);
            }

            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var accounts = scope.ServiceProvider.GetRequiredService<StaffAccounts>();
                Assert.True((await accounts.SeedDevelopmentAccountAsync(CancellationToken.None)).Succeeded);
                var db = scope.ServiceProvider.GetRequiredService<FleetIdentityDbContext>();
                Assert.Equal(originalHash, (await db.Users.SingleAsync()).PasswordHash);
            }

            if (legacyToken is not null)
            {
                using var oldSession = testHost.CreateHttpsClient(handleCookies: false);
                oldSession.DefaultRequestHeaders.Authorization = new("Bearer", legacyToken);
                Assert.Equal(HttpStatusCode.Unauthorized, (await oldSession.GetAsync("/api/auth/me")).StatusCode);
            }

            using var invalidLogin = await SendAsync(client, HttpMethod.Post, "/api/auth/login", new { username = "admin", password });
            Assert.Equal(HttpStatusCode.Unauthorized, invalidLogin.StatusCode);
            using var login = await SendAsync(client, HttpMethod.Post, "/api/auth/login", new { username = "test", password });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            var access = await ReadJsonAsync(login);
            client.DefaultRequestHeaders.Authorization = new("Bearer", access.GetProperty("accessToken").GetString());
            var userInfo = await ReadJsonAsync(await client.GetAsync("/api/auth/me"));
            Assert.Equal(FleetRoles.SuperAdmin, userInfo.GetProperty("role").GetString());
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/staff")).StatusCode);

            await using var bootstrapScope = testHost.Services.CreateAsyncScope();
            var bootstrap = bootstrapScope.ServiceProvider.GetRequiredService<StaffAccounts>();
            Assert.True((await bootstrap.BootstrapSuperAdminAsync("regular-super@example.test", "Fleet-Bootstrap!2026", CancellationToken.None)).Succeeded);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task StaffCookiesEnforceRolesCsrfAndAccountRevocation()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            using var admin = testHost.CreateHttpsClient();
            using var viewer = testHost.CreateHttpsClient();
            using var finance = testHost.CreateHttpsClient();
            using var operations = testHost.CreateHttpsClient();
            const string adminEmail = "admin@example.test";
            var password = $"Fleet!{Guid.NewGuid():N}9a";

            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var accounts = scope.ServiceProvider.GetRequiredService<StaffAccounts>();
                var bootstrap = await accounts.BootstrapAdminAsync(adminEmail, password, CancellationToken.None);
                Assert.True(bootstrap.Succeeded, string.Join(", ", bootstrap.Errors.Select(error => error.Description)));

                var identity = scope.ServiceProvider.GetRequiredService<FleetIdentityDbContext>();
                foreach (var type in new[] { typeof(StaffUser), typeof(IdentityRole<Guid>),
                    typeof(IdentityUserClaim<Guid>), typeof(IdentityRoleClaim<Guid>) })
                {
                    Assert.Equal(typeof(Guid), identity.Model.FindEntityType(type)!
                        .FindPrimaryKey()!.Properties.Single().ClrType);
                }
            }

            Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/trips")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/hangfire/")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await admin.GetAsync("/api/dashboard/maintenance-predictions")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await admin.PostAsJsonAsync("/api/auth/login", new { email = adminEmail, password })).StatusCode);

            await LoginAsync(admin, adminEmail, password);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/hangfire/")).StatusCode);
            const string jobTableExists = "SELECT CASE WHEN OBJECT_ID(N'HangFire.Job', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]";
            await using (var fleet = testHost.CreateFleetContext())
            await using (var jobs = testHost.CreateJobsContext())
            {
                Assert.Equal(0, await fleet.Database.SqlQueryRaw<int>(jobTableExists).SingleAsync());
                Assert.Equal(1, await jobs.Database.SqlQueryRaw<int>(jobTableExists).SingleAsync());
            }

            var roleList = await ReadJsonAsync(await admin.GetAsync("/api/staff/roles"));
            var roles = roleList.EnumerateArray().ToDictionary(
                role => role.GetProperty("name").GetString()!,
                role => role.GetProperty("id").GetGuid());
            Assert.Equal(4, roles.Count);
            Assert.All(roles.Values, id => Assert.NotEqual(Guid.Empty, id));

            var viewerId = await InviteAndSignInAsync(admin, viewer, "viewer@example.test", roles[FleetRoles.Viewer], password);
            await InviteAndSignInAsync(admin, finance, "finance@example.test", roles[FleetRoles.Finance], password);
            await InviteAndSignInAsync(admin, operations, "ops@example.test", roles[FleetRoles.Operations], password);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/invoices")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/staff")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/hangfire/")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await viewer.GetAsync("/api/dashboard/maintenance-predictions")).StatusCode);
            using var forbidden = await SendAsync(viewer, HttpMethod.Post, "/api/customers", new { });
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync("/api/invoices")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync("/api/trips")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync("/api/vehicles")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/vehicles")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await operations.GetAsync("/api/invoices")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await operations.GetAsync("/api/billing-lookups/customers")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync("/api/vehiclebreakdowns")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/vehiclebreakdowns")).StatusCode);
            using var forbiddenBreakdown = await SendAsync(viewer, HttpMethod.Post, "/api/vehiclebreakdowns", new { });
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenBreakdown.StatusCode);

            var created = await ReadJsonAsync(await SendAsync(operations, HttpMethod.Post, "/api/customers", new
            {
                customerCode = "TEST-01", customerName = "Test Customer", customerType = 1, creditLimit = 500m
            }));
            var customerId = created.GetProperty("data").GetGuid();
            using var update = await SendAsync(operations, HttpMethod.Put, $"/api/customers/{customerId}", new
            {
                customerName = "Test Customer", creditLimit = 500m, city = "Pune", notes = "Test dispatch instructions"
            });
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);
            var operationsDetail = (await ReadJsonAsync(await operations.GetAsync($"/api/customers/{customerId}")))
                .GetProperty("data");
            Assert.Equal("Pune", operationsDetail.GetProperty("city").GetString());
            Assert.Equal("Test dispatch instructions", operationsDetail.GetProperty("notes").GetString());
            var lookup = await ReadJsonAsync(await finance.GetAsync("/api/billing-lookups/customers?search=Test"));
            Assert.False(lookup.GetProperty("hasNext").GetBoolean());
            var option = Assert.Single(lookup.GetProperty("items").EnumerateArray());
            Assert.Equal(customerId, option.GetProperty("id").GetGuid());
            Assert.Equal("Test Customer", option.GetProperty("label").GetString());
            Assert.Equal(2, option.EnumerateObject().Count());
            var viewerCustomer = (await ReadJsonAsync(await viewer.GetAsync($"/api/customers/{customerId}")))
                .GetProperty("data");
            Assert.Equal("Test Customer", viewerCustomer.GetProperty("customerName").GetString());
            Assert.False(viewerCustomer.TryGetProperty("creditLimit", out _));
            var opsUser = await ReadJsonAsync(await operations.GetAsync("/api/auth/me"));
            Assert.Equal(FleetRoles.Operations, opsUser.GetProperty("role").GetString());
            Assert.Contains(opsUser.GetProperty("permissions").EnumerateArray(),
                permission => permission.GetString() == FleetPermissions.OperationsWrite);

            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<FleetDbContext>();
                var customer = await db.Customers.SingleAsync(entity => entity.Id == customerId);
                var actorId = opsUser.GetProperty("id").GetGuid().ToString();
                Assert.Equal(actorId, customer.CreatedBy);
                Assert.Equal(actorId, customer.UpdatedBy);
                Assert.Equal(500m, customer.CreditLimit);
            }

            var adminIdentity = await ReadJsonAsync(await admin.GetAsync("/api/auth/me"));
            var adminId = adminIdentity.GetProperty("id").GetGuid();
            using var lastAdmin = await SendAsync(admin, HttpMethod.Put, $"/api/staff/{adminId}",
                new { roleId = roles[FleetRoles.Admin], isEnabled = false });
            Assert.Equal(HttpStatusCode.Conflict, lastAdmin.StatusCode);

            using var roleChange = await SendAsync(admin, HttpMethod.Put, $"/api/staff/{viewerId}",
                new { roleId = roles[FleetRoles.Finance], isEnabled = true });
            Assert.Equal(HttpStatusCode.NoContent, roleChange.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await viewer.GetAsync("/api/auth/me")).StatusCode);
            await LoginAsync(viewer, "viewer@example.test", password);
            Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/invoices")).StatusCode);

            using var disable = await SendAsync(admin, HttpMethod.Put, $"/api/staff/{viewerId}",
                new { roleId = roles[FleetRoles.Finance], isEnabled = false });
            Assert.Equal(HttpStatusCode.NoContent, disable.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await viewer.GetAsync("/api/invoices")).StatusCode);
            using var disabledLogin = await SendAsync(viewer, HttpMethod.Post, "/api/auth/login",
                new { email = "viewer@example.test", password });
            Assert.Equal(HttpStatusCode.Unauthorized, disabledLogin.StatusCode);

            var financeId = (await ReadJsonAsync(await finance.GetAsync("/api/auth/me"))).GetProperty("id").GetGuid();
            var passwordSetup = await ReadJsonAsync(await SendAsync(admin, HttpMethod.Post,
                $"/api/staff/{financeId}/password-setup", null));
            Assert.Equal(HttpStatusCode.Unauthorized, (await finance.GetAsync("/api/auth/me")).StatusCode);
            var replacementPassword = $"Fleet!{Guid.NewGuid():N}9b";
            using var reset = await SendAsync(finance, HttpMethod.Post, "/api/auth/set-password", new
            {
                userId = financeId,
                token = passwordSetup.GetProperty("token").GetString(),
                password = replacementPassword
            });
            Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
            using var oldPassword = await SendAsync(finance, HttpMethod.Post, "/api/auth/login",
                new { email = "finance@example.test", password });
            Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);
            await LoginAsync(finance, "finance@example.test", replacementPassword);
            using var logout = await SendAsync(finance, HttpMethod.Post, "/api/auth/logout", null);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await finance.GetAsync("/api/auth/me")).StatusCode);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    [Fact]
    public async Task RoleAccessUpdatesLivePermissionsAndProtectsSuperAdmin()
    {
        await using var testHost = new FleetApiTestHost();
        try
        {
            const string adminEmail = "role-admin@example.test";
            const string superEmail = "role-super@example.test";
            const string password = "Fleet-Role-Access!2026";
            const string endpoint = "/api/role-access";
            using var admin = testHost.CreateHttpsClient();
            using var super = testHost.CreateHttpsClient();
            using var viewer = testHost.CreateHttpsClient();

            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var accounts = scope.ServiceProvider.GetRequiredService<StaffAccounts>();
                Assert.True((await accounts.BootstrapAdminAsync(adminEmail, password, CancellationToken.None)).Succeeded);
                Assert.True((await accounts.BootstrapSuperAdminAsync(superEmail, password, CancellationToken.None)).Succeeded);
                Assert.False((await accounts.BootstrapSuperAdminAsync("second@example.test", password, CancellationToken.None)).Succeeded);
            }

            await LoginAsync(admin, adminEmail, password);
            var superLogin = await LoginAsync(super, superEmail, password);
            super.DefaultRequestHeaders.Authorization = new("Bearer", superLogin.AccessToken);
            var adminProfile = await ReadJsonAsync(await admin.GetAsync("/api/auth/me"));
            var superProfile = await ReadJsonAsync(await super.GetAsync("/api/auth/me"));
            Assert.Equal(FleetRoles.SuperAdmin, superProfile.GetProperty("role").GetString());
            Assert.Equal(FleetPermissions.Configurable.Count + 1, superProfile.GetProperty("permissions").GetArrayLength());

            var data = await ReadJsonAsync(await admin.GetAsync(endpoint));
            var roles = data.GetProperty("roles").EnumerateArray().ToDictionary(role => role.GetProperty("name").GetString()!);
            Assert.Equal(5, roles.Count);
            Assert.Equal(JsonValueKind.Null, roles[FleetRoles.SuperAdmin].GetProperty("version").ValueKind);
            var viewerRole = roles[FleetRoles.Viewer];
            var viewerRoleId = viewerRole.GetProperty("id").GetGuid();
            var viewerVersion = viewerRole.GetProperty("version").GetString();
            var superRoleId = roles[FleetRoles.SuperAdmin].GetProperty("id").GetGuid();
            var superId = superProfile.GetProperty("id").GetGuid();
            var adminId = adminProfile.GetProperty("id").GetGuid();
            await InviteAndSignInAsync(admin, viewer, "role-viewer@example.test", viewerRoleId, password);
            var viewerLogin = await LoginAsync(viewer, "role-viewer@example.test", password);
            viewer.DefaultRequestHeaders.Authorization = new("Bearer", viewerLogin.AccessToken);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(endpoint)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/payments")).StatusCode);

            var grants = new[] { FleetPermissions.OperationsRead, FleetPermissions.OperationalCosts, FleetPermissions.Billing };
            using var saved = await SendAsync(admin, HttpMethod.Put, $"{endpoint}/{viewerRoleId}",
                new { permissions = grants, version = viewerVersion });
            Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/payments")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(endpoint)).StatusCode);
            var updatedProfile = await ReadJsonAsync(await viewer.GetAsync("/api/auth/me"));
            Assert.Equal(grants.Order(), updatedProfile.GetProperty("permissions").EnumerateArray()
                .Select(entry => entry.GetString()!).Order());

            using var stale = await SendAsync(admin, HttpMethod.Put, $"{endpoint}/{viewerRoleId}",
                new { permissions = Array.Empty<string>(), version = viewerVersion });
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

            data = await ReadJsonAsync(await admin.GetAsync(endpoint));
            viewerVersion = data.GetProperty("roles").EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == viewerRoleId)
                .GetProperty("version").GetString();
            using var invalid = await SendAsync(admin, HttpMethod.Put, $"{endpoint}/{viewerRoleId}",
                new { permissions = new[] { FleetPermissions.Admin }, version = viewerVersion });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            using var revoke = await SendAsync(admin, HttpMethod.Put, $"{endpoint}/{viewerRoleId}",
                new { permissions = new[] { FleetPermissions.OperationsRead }, version = viewerVersion });
            Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/payments")).StatusCode);

            using var invite = await SendAsync(admin, HttpMethod.Post, "/api/staff/invitations",
                new { email = "unapproved-super@example.test", roleId = superRoleId });
            using var promote = await SendAsync(admin, HttpMethod.Put, $"/api/staff/{adminId}",
                new { roleId = superRoleId, isEnabled = true });
            using var demote = await SendAsync(admin, HttpMethod.Put, $"/api/staff/{superId}",
                new { roleId = viewerRoleId, isEnabled = false });
            using var reset = await SendAsync(admin, HttpMethod.Post, $"/api/staff/{superId}/password-setup", null);
            using var editSuper = await SendAsync(super, HttpMethod.Put, $"{endpoint}/{superRoleId}",
                new { permissions = Array.Empty<string>(), version = "AAAAAAAAAAA=" });
            Assert.All(new[] { invite, promote, demote, reset, editSuper },
                response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));

            using var lastSuper = await SendAsync(super, HttpMethod.Put, $"/api/staff/{superId}",
                new { roleId = superRoleId, isEnabled = false });
            Assert.Equal(HttpStatusCode.Conflict, lastSuper.StatusCode);

            var adminRole = roles[FleetRoles.Admin];
            using var limitAdmin = await SendAsync(super, HttpMethod.Put, $"{endpoint}/{adminRole.GetProperty("id").GetGuid()}",
                new { permissions = Array.Empty<string>(), version = adminRole.GetProperty("version").GetString() });
            Assert.Equal(HttpStatusCode.NoContent, limitAdmin.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(endpoint)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/vehicles")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await super.GetAsync("/api/vehicles")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await super.GetAsync("/api/payments")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await super.GetAsync("/api/dashboard/maintenance-predictions")).StatusCode);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    private static async Task<Guid> InviteAndSignInAsync(
        HttpClient admin, HttpClient invitee, string email, Guid roleId, string password)
    {
        using var response = await SendAsync(admin, HttpMethod.Post, "/api/staff/invitations", new { email, roleId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var invitation = await ReadJsonAsync(response);
        var userId = invitation.GetProperty("userId").GetGuid();
        Assert.NotEqual(Guid.Empty, userId);
        var setup = new { userId, token = invitation.GetProperty("token").GetString(), password };

        using var activation = await SendAsync(invitee, HttpMethod.Post, "/api/auth/set-password", setup);
        Assert.Equal(HttpStatusCode.NoContent, activation.StatusCode);
        using var replay = await SendAsync(invitee, HttpMethod.Post, "/api/auth/set-password", setup);
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
        await LoginAsync(invitee, email, password);
        return userId;
    }

    internal static async Task<(string AccessToken, string RefreshCookie, Guid SessionId)> LoginAsync(
        HttpClient client, string email, string password)
    {
        using var response = await SendAsync(client, HttpMethod.Post, "/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), value =>
            value.StartsWith("__Host-FleetOS=", StringComparison.Ordinal) &&
            value.Contains("secure", StringComparison.OrdinalIgnoreCase) &&
            value.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        var refreshCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), value =>
            value.StartsWith("__Host-FleetOS-Refresh=", StringComparison.Ordinal));
        Assert.Contains("httponly", refreshCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", refreshCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", refreshCookie, StringComparison.OrdinalIgnoreCase);
        var json = await ReadJsonAsync(response);
        return (json.GetProperty("accessToken").GetString()!, refreshCookie.Split(';')[0], json.GetProperty("sessionId").GetGuid());
    }

    internal static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? value)
    {
        var csrf = await ReadJsonAsync(await client.GetAsync("/api/auth/csrf"));
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString());
        if (value is not null)
            request.Content = JsonContent.Create(value);
        return await client.SendAsync(request);
    }

    internal static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }

    internal sealed class FleetApiTestHost(
        IReadOnlyDictionary<string, string?>? overrides = null, TimeProvider? clock = null, IChatService? chat = null) : WebApplicationFactory<Program>
    {
        private readonly string fleetConnection = CreateConnectionString("FleetOS_AuthTests");
        private readonly string jobsConnection = CreateConnectionString("FleetOS_JobsTests");

        protected override IHost CreateHost(IHostBuilder builder)
        {
            using var jobs = CreateJobsContext();
            jobs.Database.EnsureCreated();
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = fleetConnection,
                    ["ConnectionStrings:HangfireConnection"] = jobsConnection
                });
                if (overrides is not null)
                    config.AddInMemoryCollection(overrides);
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IQdrantService>();
                services.AddScoped<IQdrantService>(_ =>
                    throw new InvalidOperationException("Fleet and authentication endpoints must work without Qdrant."));
                if (chat is not null)
                {
                    services.RemoveAll<IChatService>();
                    services.AddSingleton(chat);
                }
                if (clock is not null)
                {
                    services.RemoveAll<TimeProvider>();
                    services.AddSingleton(clock);
                }
            });
        }

        public HttpClient CreateHttpsClient(bool handleCookies = true) => CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = handleCookies
        });

        public async Task DeleteTestDatabasesAsync()
        {
            await using var fleet = CreateFleetContext();
            await using var jobs = CreateJobsContext();
            await jobs.Database.EnsureDeletedAsync();
            await fleet.Database.EnsureDeletedAsync();
        }

        public FleetDbContext CreateFleetContext() =>
            new(new DbContextOptionsBuilder<FleetDbContext>().UseSqlServer(fleetConnection).Options);

        public DbContext CreateJobsContext() =>
            new(new DbContextOptionsBuilder().UseSqlServer(jobsConnection).Options);

        private static string CreateConnectionString(string databasePrefix) => new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("FLEETOS_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB",
            InitialCatalog = $"{databasePrefix}_{Guid.NewGuid():N}",
            IntegratedSecurity = true,
            TrustServerCertificate = true
        }.ConnectionString;
    }
}
